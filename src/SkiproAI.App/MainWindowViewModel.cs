using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using SkiproAI.App.Models;
using SkiproAI.App.Services;

namespace SkiproAI.App;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IVideoDecoderService _videoDecoderService;
    private readonly IPoseEstimationService _poseEstimationService;
    private readonly IProjectService _projectService;
    private readonly IOverlayRendererService _overlayRendererService;

    [ObservableProperty]
    private string _title = "Skipro AI - v1.0";
    
    [ObservableProperty]
    private bool _isPlaying = false;
    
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
    private VideoSource? _primaryVideo;
    
    [ObservableProperty]
    private VideoSource? _secondaryVideo;
    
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
        IVideoDecoderService videoDecoderService,
        IPoseEstimationService poseEstimationService,
        IProjectService projectService,
        IOverlayRendererService overlayRendererService)
    {
        _videoDecoderService = videoDecoderService;
        _poseEstimationService = poseEstimationService;
        _projectService = projectService;
        _overlayRendererService = overlayRendererService;
        
        // 初始化Pose服务
        _ = InitializePoseServiceAsync();
        
        // 初始化图表
        InitializePlots();
    }

    private async Task InitializePoseServiceAsync()
    {
        try
        {
            await _poseEstimationService.InitializeAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Pose service initialization failed: {ex.Message}");
        }
    }

    private void InitializePlots()
    {
        // 速度和角度图表
        _speedAnglePlotModel = new PlotModel { Background = OxyColors.Transparent, TextColor = OxyColors.White };
        _speedAnglePlotModel.Axes.Add(new LinearAxis 
        { 
            Position = AxisPosition.Bottom, 
            Title = "Frame",
            TextColor = OxyColors.LightGray,
            TitleColor = OxyColors.LightGray
        });
        _speedAnglePlotModel.Axes.Add(new LinearAxis 
        { 
            Position = AxisPosition.Left, 
            Title = "Speed (km/h)",
            TextColor = OxyColors.LightGray,
            TitleColor = OxyColors.LightGray,
            Key = "SpeedAxis"
        });
        _speedAnglePlotModel.Axes.Add(new LinearAxis 
        { 
            Position = AxisPosition.Right, 
            Title = "Angle (°)",
            TextColor = OxyColors.LightGray,
            TitleColor = OxyColors.LightGray,
            Key = "AngleAxis"
        });
        
        _speedSeries.YAxisKey = "SpeedAxis";
        _angleSeries.YAxisKey = "AngleAxis";
        _speedAnglePlotModel.Series.Add(_speedSeries);
        _speedAnglePlotModel.Series.Add(_angleSeries);
        
        // 姿态得分图表
        _posturePlotModel = new PlotModel { Background = OxyColors.Transparent, TextColor = OxyColors.White };
        _posturePlotModel.Axes.Add(new LinearAxis 
        { 
            Position = AxisPosition.Bottom, 
            Title = "Frame",
            TextColor = OxyColors.LightGray,
            TitleColor = OxyColors.LightGray
        });
        _posturePlotModel.Axes.Add(new LinearAxis 
        { 
            Position = AxisPosition.Left, 
            Title = "Score",
            Minimum = 0,
            Maximum = 100,
            TextColor = OxyColors.LightGray,
            TitleColor = OxyColors.LightGray
        });
        
        _posturePlotModel.Series.Add(_balanceSeries);
        _posturePlotModel.Series.Add(_postureSeries);
    }

    public async void LoadPrimaryVideo(string filePath)
    {
        PrimaryVideo = await _videoDecoderService.LoadVideoAsync(filePath, Path.GetFileName(filePath));
        UpdateVideoInfo();
        
        // 创建新项目
        CurrentProject = _projectService.CreateProject(
            Path.GetFileNameWithoutExtension(filePath),
            "Ski analysis project",
            filePath);
        
        // 读取第一帧
        await ReadFrame(0);
    }

    public async void LoadSecondaryVideo(string filePath)
    {
        SecondaryVideo = await _videoDecoderService.LoadVideoAsync(filePath, Path.GetFileName(filePath));
        
        // 读取第一帧
        await ReadSecondaryFrame(0);
    }

    public void TogglePlayPause()
    {
        if (IsPlaying)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    public void Play()
    {
        if (PrimaryVideo == null) return;
        
        IsPlaying = true;
        _playCts = new CancellationTokenSource();
        
        Task.Run(async () =>
        {
            while (!_playCts.Token.IsCancellationRequested && IsPlaying)
            {
                if (!IsSeeking)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        NextFrame();
                    });
                }
                await Task.Delay((int)(1000 / PrimaryVideo.Fps));
            }
        }, _playCts.Token);
    }

    public void Pause()
    {
        IsPlaying = false;
        _playCts?.Cancel();
    }

    public async void PreviousFrame()
    {
        if (CurrentFrameNumber > 0)
        {
            await ReadFrame(CurrentFrameNumber - 1);
        }
    }

    public async void NextFrame()
    {
        if (PrimaryVideo != null && CurrentFrameNumber < PrimaryVideo.TotalFrames - 1)
        {
            await ReadFrame(CurrentFrameNumber + 1);
        }
        else
        {
            Pause();
        }
    }

    public async void SeekToPosition(double position)
    {
        if (PrimaryVideo == null) return;
        
        var frameNumber = (int)(position / 100 * PrimaryVideo.TotalFrames);
        await ReadFrame(frameNumber);
    }

    public async Task RunPoseAnalysisAsync()
    {
        if (PrimaryVideo == null || CurrentProject == null)
            throw new InvalidOperationException("Please load a video first");
        
        // 清空现有数据
        CurrentProject.PoseResults.Clear();
        CurrentProject.FrameMetrics.Clear();
        ClearPlotData();
        
        var progress = new Progress<double>(p =>
        {
            Title = $"Skipro AI - Analyzing... {p:F0}%";
        });
        
        await foreach (var poseResult in _poseEstimationService.AnalyzeVideoAsync(
            PrimaryVideo, progress, CancellationToken.None))
        {
            CurrentProject.PoseResults.Add(poseResult);
            var metrics = _poseEstimationService.CalculateMetrics(poseResult);
            CurrentProject.FrameMetrics.Add(metrics);
            
            // 更新图表数据
            _speedSeries.Points.Add(new DataPoint(poseResult.FrameNumber, metrics.SpeedKmh));
            _angleSeries.Points.Add(new DataPoint(poseResult.FrameNumber, metrics.EdgeAngle));
            _balanceSeries.Points.Add(new DataPoint(poseResult.FrameNumber, metrics.BalanceScore));
            _postureSeries.Points.Add(new DataPoint(poseResult.FrameNumber, metrics.PostureScore));
        }
        
        Title = "Skipro AI - v1.0";
        
        // 更新当前帧数据
        if (CurrentFrameNumber < CurrentProject.FrameMetrics.Count)
        {
            CurrentMetrics = CurrentProject.FrameMetrics[CurrentFrameNumber];
            CurrentPoseResult = CurrentProject.PoseResults[CurrentFrameNumber];
        }
        
        RefreshPlots();
    }

    public async Task ExportVideoAsync(string outputPath, IProgress<double> progress)
    {
        if (CurrentProject == null)
            throw new InvalidOperationException("No project to export");
        
        await _projectService.ExportVideoAsync(CurrentProject, outputPath, true, CancellationToken.None, progress);
    }

    public async Task ExportCsvAsync(string outputPath)
    {
        if (CurrentProject == null)
            throw new InvalidOperationException("No project to export");
        
        await _projectService.ExportCsvDataAsync(CurrentProject, outputPath);
    }

    public async Task ExportReportAsync(string outputPath, string format)
    {
        if (CurrentProject == null)
            throw new InvalidOperationException("No project to export");
        
        await _projectService.ExportReportAsync(CurrentProject, outputPath, format);
    }

    public async Task SaveProjectAsync(string filePath)
    {
        if (CurrentProject == null)
            throw new InvalidOperationException("No project to save");
        
        await _projectService.SaveProjectAsync(CurrentProject, filePath);
    }

    public async Task LoadProjectAsync(string filePath)
    {
        CurrentProject = await _projectService.LoadProjectAsync(filePath);
        
        // 加载视频
        if (!string.IsNullOrEmpty(CurrentProject.PrimaryVideoPath) && File.Exists(CurrentProject.PrimaryVideoPath))
        {
            await LoadVideoAsync(CurrentProject.PrimaryVideoPath, true);
        }
        
        if (!string.IsNullOrEmpty(CurrentProject.SecondaryVideoPath) && File.Exists(CurrentProject.SecondaryVideoPath))
        {
            await LoadVideoAsync(CurrentProject.SecondaryVideoPath, false);
        }
        
        // 更新图表
        UpdatePlotFromProject();
        RefreshPlots();
    }

    private async Task LoadVideoAsync(string filePath, bool isPrimary)
    {
        var video = await _videoDecoderService.LoadVideoAsync(filePath, Path.GetFileName(filePath));
        
        if (isPrimary)
        {
            PrimaryVideo = video;
            UpdateVideoInfo();
            await ReadFrame(0);
        }
        else
        {
            SecondaryVideo = video;
            await ReadSecondaryFrame(0);
        }
    }

    private async Task ReadFrame(int frameNumber)
    {
        if (PrimaryVideo == null) return;
        
        var frame = await _videoDecoderService.ReadFrameAsync(PrimaryVideo, frameNumber);
        if (frame != null)
        {
            CurrentFrameNumber = frameNumber;
            CurrentTime = TimeSpan.FromSeconds((double)frameNumber / PrimaryVideo.Fps);
            Progress = (double)frameNumber / PrimaryVideo.TotalFrames * 100;
            
            // 获取当前帧的分析结果
            if (CurrentProject?.PoseResults != null && frameNumber < CurrentProject.PoseResults.Count)
            {
                CurrentPoseResult = CurrentProject.PoseResults[frameNumber];
                CurrentMetrics = CurrentProject.FrameMetrics[frameNumber];
            }
        }
        
        // 同步副视频
        if (SecondaryVideo != null)
        {
            await ReadSecondaryFrame(frameNumber);
        }
    }

    private async Task ReadSecondaryFrame(int frameNumber)
    {
        if (SecondaryVideo == null) return;
        
        // 简化版：直接同步帧号，先不做偏移计算，保证基本可用
        var adjustedFrame = Math.Clamp(frameNumber, 0, SecondaryVideo.TotalFrames - 1);
        await _videoDecoderService.ReadFrameAsync(SecondaryVideo, adjustedFrame);
    }

    private void UpdateVideoInfo()
    {
        if (PrimaryVideo == null) return;
        
        // 双视频时取较短的那个的总长度
        if (SecondaryVideo != null)
        {
            TotalFrames = Math.Min(PrimaryVideo.TotalFrames, SecondaryVideo.TotalFrames);
            TotalTime = TimeSpan.FromTicks(Math.Min(PrimaryVideo.TotalDuration.Ticks, SecondaryVideo.TotalDuration.Ticks));
        }
        else
        {
            TotalFrames = PrimaryVideo.TotalFrames;
            TotalTime = PrimaryVideo.TotalDuration;
        }
    }

    private void ClearPlotData()
    {
        _speedSeries.Points.Clear();
        _angleSeries.Points.Clear();
        _balanceSeries.Points.Clear();
        _postureSeries.Points.Clear();
    }

    private void UpdatePlotFromProject()
    {
        ClearPlotData();
        
        if (CurrentProject?.FrameMetrics == null) return;
        
        foreach (var metrics in CurrentProject.FrameMetrics)
        {
            _speedSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.SpeedKmh));
            _angleSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.EdgeAngle));
            _balanceSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.BalanceScore));
            _postureSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.PostureScore));
        }
    }

    private void RefreshPlots()
    {
        _speedAnglePlotModel?.InvalidatePlot(true);
        _posturePlotModel?.InvalidatePlot(true);
    }

    public void UpdateCharts(OxyPlot.Wpf.PlotView speedAnglePlot, OxyPlot.Wpf.PlotView posturePlot)
    {
        if (speedAnglePlot.Model != _speedAnglePlotModel)
        {
            speedAnglePlot.Model = _speedAnglePlotModel;
        }
        
        if (posturePlot.Model != _posturePlotModel)
        {
            posturePlot.Model = _posturePlotModel;
        }
        
        _speedAnglePlotModel?.InvalidatePlot(false);
        _posturePlotModel?.InvalidatePlot(false);
    }

    ~MainWindowViewModel()
    {
        Pause();
        _poseEstimationService.Shutdown();
        
        if (PrimaryVideo != null)
        {
            _videoDecoderService.UnloadVideo(PrimaryVideo);
        }
        
        if (SecondaryVideo != null)
        {
            _videoDecoderService.UnloadVideo(SecondaryVideo);
        }
    }
}
