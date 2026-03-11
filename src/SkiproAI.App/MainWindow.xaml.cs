using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using SkiproAI.App.Models;
using SkiproAI.App.Services;

namespace SkiproAI.App;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly IVideoPlaybackService _videoPlaybackService;
    private readonly IPoseEstimationService _poseEstimationService;
    
    private bool _isPlaying = false;
    private CancellationTokenSource? _playCts;
    private PlotModel? _speedAnglePlotModel;
    private PlotModel? _posturePlotModel;
    private readonly LineSeries _speedSeries = new() { Title = "Speed (km/h)", Color = OxyColors.Green };
    private readonly LineSeries _angleSeries = new() { Title = "Edge Angle (°)", Color = OxyColors.Blue };
    private readonly LineSeries _balanceSeries = new() { Title = "Balance Score", Color = OxyColors.Teal };
    private readonly LineSeries _postureSeries = new() { Title = "Posture Score", Color = OxyColors.Red };

    public MainWindow()
    {
        InitializeComponent();
        
        // 手动创建服务实例，避免依赖注入问题
        _videoPlaybackService = new SimpleVideoPlaybackService();
        _poseEstimationService = new SimplePoseEstimationService();
        
        // 注入MediaElement到播放服务
        _videoPlaybackService.SetMediaElements(PrimaryVideoPlayer, SecondaryVideoPlayer);
        
        // 初始化图表
        InitializePlots();
        
        // 订阅播放状态变更
        _videoPlaybackService.PlaybackStateChanged += OnPlaybackStateChanged;
    }

    private void InitializePlots()
    {
        _speedAnglePlotModel = new PlotModel { Title = "速度与角度" };
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "速度 (km/h)", Minimum = 0, Maximum = 100 });
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Right, Title = "角度 (°)", Minimum = -30, Maximum = 30 });
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "帧" });
        _speedAnglePlotModel.Series.Add(_speedSeries);
        _speedAnglePlotModel.Series.Add(_angleSeries);
        SpeedAnglePlot.Model = _speedAnglePlotModel;

        _posturePlotModel = new PlotModel { Title = "姿态评分" };
        _posturePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Minimum = 0, Maximum = 100 });
        _posturePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "帧" });
        _posturePlotModel.Series.Add(_balanceSeries);
        _posturePlotModel.Series.Add(_postureSeries);
        PosturePlot.Model = _posturePlotModel;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space:
                PlayPauseButton_Click(sender, e);
                e.Handled = true;
                break;
            case Key.Left:
                PrevFrameButton_Click(sender, e);
                e.Handled = true;
                break;
            case Key.Right:
                NextFrameButton_Click(sender, e);
                e.Handled = true;
                break;
            case Key.O:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    OpenPrimaryButton_Click(sender, e);
                    e.Handled = true;
                }
                break;
        }
    }

    private async void OpenPrimaryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "视频文件|*.mp4;*.avi;*.mov;*.mkv|所有文件|*.*",
            Title = "选择主视频文件"
        };
        
        if (dialog.ShowDialog() == true)
        {
            await _videoPlaybackService.LoadVideoAsync(dialog.FileName, isPrimary: true);
            UpdateTimeDisplay();
        }
    }

    private async void OpenSecondaryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "视频文件|*.mp4;*.avi;*.mov;*.mkv|所有文件|*.*",
            Title = "选择副视频文件"
        };
        
        if (dialog.ShowDialog() == true)
        {
            await _videoPlaybackService.LoadVideoAsync(dialog.FileName, isPrimary: false);
        }
    }

    private void PlayPauseButton_Click(object sender, RoutedEventArgs e)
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

    private void Play()
    {
        _videoPlaybackService.Play();
        _isPlaying = true;
        PlayPauseButton.Content = "⏸️ Pause";
        _ = UpdatePlaybackProgressLoop();
    }

    private void Pause()
    {
        _videoPlaybackService.Pause();
        _isPlaying = false;
        PlayPauseButton.Content = "▶️ Play";
        _playCts?.Cancel();
    }

    private void PrevFrameButton_Click(object sender, RoutedEventArgs e)
    {
        _videoPlaybackService.PreviousFrame();
        UpdateCurrentFrameData();
        UpdateTimeDisplay();
    }

    private void NextFrameButton_Click(object sender, RoutedEventArgs e)
    {
        _videoPlaybackService.NextFrame();
        UpdateCurrentFrameData();
        UpdateTimeDisplay();
    }

    private async void AnalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        var videoInfo = new VideoInfo
        {
            TotalDuration = _videoPlaybackService.TotalDuration
        };
        
        var progress = new Progress<double>(p => ProgressSlider.Value = p);
        var cts = new CancellationTokenSource();
        
        // 清空旧数据
        _speedSeries.Points.Clear();
        _angleSeries.Points.Clear();
        _balanceSeries.Points.Clear();
        _postureSeries.Points.Clear();
        
        await foreach (var frameResult in _poseEstimationService.AnalyzeVideoAsync(videoInfo, progress, cts.Token))
        {
            var metrics = _poseEstimationService.CalculateMetrics(frameResult);
            AddMetricsToPlots(metrics);
        }
        
        MessageBox.Show("视频分析完成！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ProgressSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
    {
        Pause();
    }

    private void ProgressSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        if (ProgressSlider.Value is double value && _videoPlaybackService.TotalDuration > TimeSpan.Zero)
        {
            var time = TimeSpan.FromSeconds(value / 100 * _videoPlaybackService.TotalDuration.TotalSeconds);
            _videoPlaybackService.SeekTo(time);
            UpdateCurrentFrameData();
            UpdateTimeDisplay();
        }
    }

    private void PrimaryVideoPlayer_MediaOpened(object sender, RoutedEventArgs e)
    {
        UpdateTimeDisplay();
    }

    private void OnPlaybackStateChanged(object? sender, EventArgs e)
    {
        _isPlaying = _videoPlaybackService.IsPlaying;
        PlayPauseButton.Content = _isPlaying ? "⏸️ Pause" : "▶️ Play";
    }

    private async Task UpdatePlaybackProgressLoop()
    {
        _playCts = new CancellationTokenSource();
        
        while (!_playCts.IsCancellationRequested && _videoPlaybackService.IsPlaying)
        {
            UpdateTimeDisplay();
            UpdateCurrentFrameData();
            await Task.Delay(33, _playCts.Token);
        }
    }

    private void UpdateTimeDisplay()
    {
        var current = _videoPlaybackService.CurrentTime;
        var total = _videoPlaybackService.TotalDuration;
        
        // 修复Duration问题
        if (PrimaryVideoPlayer.NaturalDuration.HasTimeSpan)
        {
            total = PrimaryVideoPlayer.NaturalDuration.TimeSpan;
        }
        
        TimeText.Text = $"{current:hh\\:mm\\:ss} / {total:hh\\:mm\\:ss}";
        ProgressSlider.Value = total.TotalSeconds > 0 ? current.TotalSeconds / total.TotalSeconds * 100 : 0;
    }

    private void UpdateCurrentFrameData()
    {
        var currentTime = _videoPlaybackService.CurrentTime;
        var frameNumber = (int)(currentTime.TotalSeconds * 30);
        
        // 生成模拟数据
        var frameResult = new FramePoseResult
        {
            FrameNumber = frameNumber,
            Timestamp = currentTime,
            Landmarks = new List<PoseLandmark>()
        };
        
        var metrics = _poseEstimationService.CalculateMetrics(frameResult);
        
        // 更新UI
        SpeedText.Text = $"{metrics.SpeedKmh:F1} km/h";
        AngleText.Text = $"{metrics.EdgeAngle:F1}°";
        GForceText.Text = $"{metrics.GForce:F1} G";
        KneeAngleText.Text = $"{metrics.KneeAngle:F1}°";
        PostureScoreText.Text = $"{metrics.PostureScore:F0}/100";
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
}
