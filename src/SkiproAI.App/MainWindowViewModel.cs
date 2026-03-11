using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using SkiproAI.App.Models;
using SkiproAI.App.Services;

namespace SkiproAI.App;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IVideoPlaybackService _videoPlaybackService;
    private readonly IPoseEstimationService _poseEstimationService;
    private readonly IProjectService _projectService;

    [ObservableProperty]
    private string _title = "Skipro AI - v1.0";
    
    [ObservableProperty]
    private bool _isPlaying = false;
    
    [ObservableProperty]
    private string _playButtonText = "▶️ Play";
    
    [ObservableProperty]
    private double _progress = 0;
    
    [ObservableProperty]
    private TimeSpan _currentTime = TimeSpan.Zero;
    
    [ObservableProperty]
    private TimeSpan _totalTime = TimeSpan.Zero;
    
    [ObservableProperty]
    private int _currentFrameNumber = 0;
    
    [ObservableProperty]
    private int _totalFrames = 0;
    
    [ObservableProperty]
    private VideoInfo? _primaryVideo;
    
    [ObservableProperty]
    private VideoInfo? _secondaryVideo;
    
    [ObservableProperty]
    private SkiMetrics? _currentMetrics;
    
    [ObservableProperty]
    private FramePoseResult? _currentPoseResult;
    
    [ObservableProperty]
    private ProjectSession? _currentProject;

    public bool IsSeeking { get; set; } = false;
    
    private CancellationTokenSource? _playCts;
    private PlotModel? _speedAnglePlotModel;
    private PlotModel? _posturePlotModel;
    private readonly LineSeries _speedSeries = new() { Title = "Speed (km/h)", Color = OxyColors.Green };
    private readonly LineSeries _angleSeries = new() { Title = "Edge Angle (°)", Color = OxyColors.Blue };
    private readonly LineSeries _balanceSeries = new() { Title = "Balance Score", Color = OxyColors.Teal };
    private readonly LineSeries _postureSeries = new() { Title = "Posture Score", Color = OxyColors.Red };

    public MainWindowViewModel(
        IVideoPlaybackService videoPlaybackService,
        IPoseEstimationService poseEstimationService,
        IProjectService projectService)
    {
        _videoPlaybackService = videoPlaybackService;
        _poseEstimationService = poseEstimationService;
        _projectService = projectService;
        
        // 初始化Pose服务
        _ = InitializePoseServiceAsync();
        
        // 初始化图表
        InitializePlots();
        
        // 订阅播放状态变更
        _videoPlaybackService.PlaybackStateChanged += OnPlaybackStateChanged;
    }

    public PlotModel SpeedAnglePlotModel => _speedAnglePlotModel ??= CreateSpeedAnglePlot();
    public PlotModel PosturePlotModel => _posturePlotModel ??= CreatePosturePlot();

    [RelayCommand]
    private async Task OpenPrimaryVideo()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "视频文件|*.mp4;*.avi;*.mov;*.mkv|所有文件|*.*",
            Title = "选择主视频文件"
        };
        
        if (dialog.ShowDialog() == true)
        {
            await _videoPlaybackService.LoadVideoAsync(dialog.FileName, isPrimary: true);
            PrimaryVideo = new VideoInfo
            {
                FilePath = dialog.FileName,
                DisplayName = Path.GetFileName(dialog.FileName),
                TotalDuration = _videoPlaybackService.TotalDuration
            };
            TotalTime = _videoPlaybackService.TotalDuration;
            TotalFrames = (int)(TotalTime.TotalSeconds * 30);
        }
    }

    [RelayCommand]
    private async Task OpenSecondaryVideo()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "视频文件|*.mp4;*.avi;*.mov;*.mkv|所有文件|*.*",
            Title = "选择副视频文件"
        };
        
        if (dialog.ShowDialog() == true)
        {
            await _videoPlaybackService.LoadVideoAsync(dialog.FileName, isPrimary: false);
            SecondaryVideo = new VideoInfo
            {
                FilePath = dialog.FileName,
                DisplayName = Path.GetFileName(dialog.FileName),
                TotalDuration = _videoPlaybackService.TotalDuration
            };
        }
    }

    [RelayCommand]
    private void PlayPause()
    {
        if (_videoPlaybackService.IsPlaying)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    [RelayCommand]
    private void Play()
    {
        if (PrimaryVideo == null) return;
        
        _videoPlaybackService.Play();
        IsPlaying = true;
        _ = UpdatePlaybackProgressLoop();
    }

    [RelayCommand]
    private void Pause()
    {
        _videoPlaybackService.Pause();
        IsPlaying = false;
        _playCts?.Cancel();
    }

    [RelayCommand]
    private void NextFrame()
    {
        _videoPlaybackService.NextFrame();
        UpdateCurrentFrameData();
    }

    [RelayCommand]
    private void PreviousFrame()
    {
        _videoPlaybackService.PreviousFrame();
        UpdateCurrentFrameData();
    }

    [RelayCommand]
    private void Seek(double value)
    {
        if (!IsSeeking || TotalTime == TimeSpan.Zero) return;
        
        var time = TimeSpan.FromSeconds(value * TotalTime.TotalSeconds);
        _videoPlaybackService.SeekTo(time);
        CurrentTime = time;
        CurrentFrameNumber = (int)(time.TotalSeconds * 30);
        UpdateCurrentFrameData();
    }

    [RelayCommand]
    private void SpeedUp()
    {
        var currentSpeed = 1.0;
        _videoPlaybackService.SetSpeed(currentSpeed * 1.5);
    }

    [RelayCommand]
    private void SlowDown()
    {
        var currentSpeed = 1.0;
        _videoPlaybackService.SetSpeed(currentSpeed * 0.5);
    }

    [RelayCommand]
    private void NormalSpeed()
    {
        _videoPlaybackService.SetSpeed(1.0);
    }

    [RelayCommand]
    private async Task AnalyzeVideo()
    {
        if (PrimaryVideo == null) return;
        
        var progress = new Progress<double>(p => Progress = p);
        var cts = new CancellationTokenSource();
        
        await foreach (var frameResult in _poseEstimationService.AnalyzeVideoAsync(PrimaryVideo, progress, cts.Token))
        {
            var metrics = _poseEstimationService.CalculateMetrics(frameResult);
            AddMetricsToPlots(metrics);
        }
        
        Progress = 100;
        MessageBox.Show("视频分析完成！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async Task InitializePoseServiceAsync()
    {
        await _poseEstimationService.InitializeAsync();
    }

    private void InitializePlots()
    {
        _speedAnglePlotModel = new PlotModel { Title = "速度与角度" };
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "速度 (km/h)", Minimum = 0, Maximum = 100 });
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Right, Title = "角度 (°)", Minimum = -30, Maximum = 30 });
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "帧" });
        _speedAnglePlotModel.Series.Add(_speedSeries);
        _speedAnglePlotModel.Series.Add(_angleSeries);

        _posturePlotModel = new PlotModel { Title = "姿态评分" };
        _posturePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Minimum = 0, Maximum = 100 });
        _posturePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "帧" });
        _posturePlotModel.Series.Add(_balanceSeries);
        _posturePlotModel.Series.Add(_postureSeries);
    }

    private PlotModel CreateSpeedAnglePlot()
    {
        InitializePlots();
        return _speedAnglePlotModel!;
    }

    private PlotModel CreatePosturePlot()
    {
        InitializePlots();
        return _posturePlotModel!;
    }

    private async Task UpdatePlaybackProgressLoop()
    {
        _playCts = new CancellationTokenSource();
        
        while (!_playCts.IsCancellationRequested && _videoPlaybackService.IsPlaying)
        {
            CurrentTime = _videoPlaybackService.CurrentTime;
            Progress = TotalTime.TotalSeconds > 0 ? CurrentTime.TotalSeconds / TotalTime.TotalSeconds * 100 : 0;
            CurrentFrameNumber = (int)(CurrentTime.TotalSeconds * 30);
            
            UpdateCurrentFrameData();
            
            await Task.Delay(33, _playCts.Token);
        }
    }

    private void UpdateCurrentFrameData()
    {
        if (PrimaryVideo == null) return;
        
        // 生成模拟数据
        var frameResult = new FramePoseResult
        {
            FrameNumber = CurrentFrameNumber,
            Timestamp = CurrentTime,
            Landmarks = new List<PoseLandmark>()
        };
        
        CurrentMetrics = _poseEstimationService.CalculateMetrics(frameResult);
        CurrentPoseResult = frameResult;
    }

    private void AddMetricsToPlots(SkiMetrics metrics)
    {
        _speedSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.SpeedKmh));
        _angleSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.EdgeAngle));
        _balanceSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.BalanceScore));
        _postureSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.PostureScore));
        
        _speedAnglePlotModel?.InvalidatePlot(true);
        _posturePlotModel?.InvalidatePlot(true);
    }

    private void OnPlaybackStateChanged(object? sender, EventArgs e)
    {
        IsPlaying = _videoPlaybackService.IsPlaying;
        PlayButtonText = IsPlaying ? "⏸️ Pause" : "▶️ Play";
    }
}
