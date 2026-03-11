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
    private readonly ISnowboardAnalysisService _snowboardAnalysisService;
    private readonly List<SnowboardMetrics> _recentSnowboardMetrics = new();
    private SnowboardMetrics? _currentSnowboardMetrics;
    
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
        
        // 手动创建服务实例
        _videoPlaybackService = new SimpleVideoPlaybackService();
        _poseEstimationService = new SimplePoseEstimationService();
        _snowboardAnalysisService = new SimpleSnowboardAnalysisService();
        
        // 注入MediaElement到播放服务（两个视频同步播放）
        _videoPlaybackService.SetMediaElements(AnalyzedVideoPlayer, OriginalVideoPlayer);
        
        // 初始化图表
        InitializePlots();
        
        // 订阅播放状态变更
        _videoPlaybackService.PlaybackStateChanged += OnPlaybackStateChanged;
        
        // 初始化图表（额外添加双板专项图表）
        InitializeSnowboardPlots();
    }

    private void InitializePlots()
    {
        _speedAnglePlotModel = new PlotModel { Title = "速度与角度变化" };
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "速度 (km/h)", Minimum = 0, Maximum = 100 });
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Right, Title = "角度 (°)", Minimum = -30, Maximum = 30 });
        _speedAnglePlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "帧" });
        _speedAnglePlotModel.Series.Add(_speedSeries);
        _speedAnglePlotModel.Series.Add(_angleSeries);
        SpeedAnglePlot.Model = _speedAnglePlotModel;

        _posturePlotModel = new PlotModel { Title = "姿态评分变化" };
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
                    OpenVideoButton_Click(sender, e);
                    e.Handled = true;
                }
                break;
        }
    }

    private async void OpenVideoButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "视频文件|*.mp4;*.avi;*.mov;*.mkv|所有文件|*.*",
            Title = "选择滑雪视频文件"
        };
        
        if (dialog.ShowDialog() == true)
        {
            // 同一个视频加载到两个播放器
            await _videoPlaybackService.LoadVideoAsync(dialog.FileName, isPrimary: true);
            await _videoPlaybackService.LoadVideoAsync(dialog.FileName, isPrimary: false);
            UpdateTimeDisplay();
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
        PlayPauseButton.Content = "⏸️ 暂停";
        _ = UpdatePlaybackProgressLoop();
    }

    private void Pause()
    {
        _videoPlaybackService.Pause();
        _isPlaying = false;
        PlayPauseButton.Content = "▶️ 播放";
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
        
        AnalyzeButton.Content = "⏳ 分析中...";
        AnalyzeButton.IsEnabled = false;
        
        await foreach (var frameResult in _poseEstimationService.AnalyzeVideoAsync(videoInfo, progress, cts.Token))
        {
            var metrics = _poseEstimationService.CalculateMetrics(frameResult);
            AddMetricsToPlots(metrics);
        }
        
        AnalyzeButton.Content = "🔍 开始分析";
        AnalyzeButton.IsEnabled = true;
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

    private void AnalyzedVideoPlayer_MediaOpened(object sender, RoutedEventArgs e)
    {
        UpdateTimeDisplay();
    }

    private void OnPlaybackStateChanged(object? sender, EventArgs e)
    {
        _isPlaying = _videoPlaybackService.IsPlaying;
        PlayPauseButton.Content = _isPlaying ? "⏸️ 暂停" : "▶️ 播放";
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
        
        // 生成双板数据
        if (_snowboardAnalysisService != null)
        {
            var snowboardMetrics = _snowboardAnalysisService.AnalyzeSnowboardPoseAsync(frameResult).Result;
            _currentSnowboardMetrics = snowboardMetrics;
            _recentSnowboardMetrics.Add(snowboardMetrics);
            
            // 保持最近50帧数据
            if (_recentSnowboardMetrics.Count > 50)
            {
                _recentSnowboardMetrics.RemoveAt(0);
            }
            
            UpdateSnowboardUI(snowboardMetrics);
        }
        
        // 更新主界面数据
        SpeedText.Text = $"{metrics.SpeedKmh:F1} km/h";
        AngleText.Text = $"{metrics.EdgeAngle:F1}°";
        GForceText.Text = $"{metrics.GForce:F1} G";
        KneeAngleText.Text = $"{metrics.KneeAngle:F1}°";
        PostureScoreText.Text = $"{metrics.PostureScore:F0}/100";
        
        // 更新视频叠加层数据
        OverlaySpeedText.Text = $"Speed: {metrics.SpeedKmh:F1} km/h";
        OverlayAngleText.Text = $"Edge Angle: {metrics.EdgeAngle:F1}°";
        OverlayGForceText.Text = $"G-Force: {metrics.GForce:F1} G";
        OverlayPostureText.Text = $"Posture: {metrics.PostureScore:F0}/100";
        OverlayFrameText.Text = $"Frame: {frameNumber}";
        
        // 根据速度更新状态
        if (metrics.SpeedKmh > 60)
        {
            OverlayStatusText.Text = "Status: 高速滑行";
            OverlayStatusText.Foreground = System.Windows.Media.Brushes.OrangeRed;
        }
        else if (metrics.SpeedKmh > 30)
        {
            OverlayStatusText.Text = "Status: 正常滑行";
            OverlayStatusText.Foreground = System.Windows.Media.Brushes.LightGreen;
        }
        else
        {
            OverlayStatusText.Text = "Status: 低速/制动";
            OverlayStatusText.Foreground = System.Windows.Media.Brushes.Yellow;
        }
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

    #region 双板专项分析

    private PlotModel? _snowboardPlotModel;
    private readonly LineSeries _leftBoardAngleSeries = new() { Title = "左板角度 (°)", Color = OxyColors.Cyan };
    private readonly LineSeries _rightBoardAngleSeries = new() { Title = "右板角度 (°)", Color = OxyColors.Turquoise };
    private readonly LineSeries _parallelismSeries = new() { Title = "平行度", Color = OxyColors.LimeGreen };
    private readonly LineSeries _synchronizationSeries = new() { Title = "同步度", Color = OxyColors.Gold };

    private void InitializeSnowboardPlots()
    {
        // 双板专项图表（暂时注释掉，避免UI布局问题，下一个版本完善）
        // 先保持代码逻辑完整，但不添加到UI
        _snowboardPlotModel = new PlotModel { Title = "双板专项指标" };
        _snowboardPlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "角度 (°)", Minimum = -40, Maximum = 40, Key = "AngleAxis" });
        _snowboardPlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Right, Title = "评分 (0-100)", Minimum = 0, Maximum = 100, Key = "ScoreAxis" });
        _snowboardPlotModel.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = "帧" });
        _snowboardPlotModel.Series.Add(_leftBoardAngleSeries);
        _snowboardPlotModel.Series.Add(_rightBoardAngleSeries);
        _snowboardPlotModel.Series.Add(_parallelismSeries);
        _snowboardPlotModel.Series.Add(_synchronizationSeries);
    }

    private async void AnalyzeSnowboardButton_Click(object sender, RoutedEventArgs e)
    {
        var videoInfo = new VideoInfo
        {
            TotalDuration = _videoPlaybackService.TotalDuration
        };
        
        var progress = new Progress<double>(p => ProgressSlider.Value = p);
        var cts = new CancellationTokenSource();
        
        // 清空旧数据
        _leftBoardAngleSeries.Points.Clear();
        _rightBoardAngleSeries.Points.Clear();
        _parallelismSeries.Points.Clear();
        _synchronizationSeries.Points.Clear();
        _recentSnowboardMetrics.Clear();
        
        AnalyzeButton.Content = "⏳ 双板分析中...";
        AnalyzeButton.IsEnabled = false;
        
        await foreach (var snowboardMetrics in _snowboardAnalysisService.AnalyzeSnowboardVideoAsync(videoInfo, progress, cts.Token))
        {
            _currentSnowboardMetrics = snowboardMetrics;
            _recentSnowboardMetrics.Add(snowboardMetrics);
            
            // 保持最近100帧数据
            if (_recentSnowboardMetrics.Count > 100)
            {
                _recentSnowboardMetrics.RemoveAt(0);
            }
            
            AddSnowboardMetricsToPlots(snowboardMetrics);
            UpdateSnowboardUI(snowboardMetrics);
        }
        
        AnalyzeButton.Content = "🔍 开始分析";
        AnalyzeButton.IsEnabled = true;
        MessageBox.Show("双板专项分析完成！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void AddSnowboardMetricsToPlots(SnowboardMetrics metrics)
    {
        _leftBoardAngleSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.BoardAngleLeft));
        _rightBoardAngleSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.BoardAngleRight));
        _parallelismSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.ParallelismScore));
        _synchronizationSeries.Points.Add(new DataPoint(metrics.FrameNumber, metrics.SynchronizationScore));
        
        _snowboardPlotModel?.InvalidatePlot(true);
    }

    private void UpdateSnowboardUI(SnowboardMetrics metrics)
    {
        // 更新双板专项指标UI
        LeftBoardAngleText.Text = $"{metrics.BoardAngleLeft:F1}°";
        RightBoardAngleText.Text = $"{metrics.BoardAngleRight:F1}°";
        BoardDistanceText.Text = $"{metrics.BoardDistance:F1} cm";
        ParallelismText.Text = $"{metrics.ParallelismScore:F0}/100";
        SynchronizationText.Text = $"{metrics.SynchronizationScore:F0}/100";
        SnowboardScoreText.Text = $"{metrics.OverallSnowboardScore:F0}/100";
        
        // 更新转弯阶段显示
        TurnPhaseText.Text = metrics.TurnPhase switch
        {
            SnowboardTurnPhase.Initiation => "发起 Initiation",
            SnowboardTurnPhase.EdgeChange => "换刃 EdgeChange",
            SnowboardTurnPhase.Carving => "刻滑 Carving",
            SnowboardTurnPhase.Exit => "出弯 Exit",
            SnowboardTurnPhase.Transition => "过渡 Transition",
            _ => "未知"
        };
        
        // 更新叠加层双板数据
        OverlayLeftBoardText.Text = $"Left Board: {metrics.BoardAngleLeft:F1}°";
        OverlayRightBoardText.Text = $"Right Board: {metrics.BoardAngleRight:F1}°";
        OverlayParallelismText.Text = $"Parallelism: {metrics.ParallelismScore:F0}/100";
        OverlaySnowboardScoreText.Text = $"Snowboard: {metrics.OverallSnowboardScore:F0}/100";
    }

    #endregion
}
