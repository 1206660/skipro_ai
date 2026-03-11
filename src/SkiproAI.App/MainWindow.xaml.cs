using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using SkiproAI.App.Services;

namespace SkiproAI.App;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly IVideoPlaybackService _videoPlaybackService;
    private readonly MainWindowViewModel _viewModel;

    public MainWindow(MainWindowViewModel viewModel, IVideoPlaybackService videoPlaybackService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        _videoPlaybackService = videoPlaybackService;
        
        // 注入MediaElement到播放服务
        _videoPlaybackService.SetMediaElements(PrimaryVideoPlayer, SecondaryVideoPlayer);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space:
                _viewModel.PlayPauseCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Left:
                _viewModel.PreviousFrameCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Right:
                _viewModel.NextFrameCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Up:
                _viewModel.SpeedUpCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Down:
                _viewModel.SlowDownCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.O:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    _viewModel.OpenPrimaryVideoCommand.Execute(null);
                    e.Handled = true;
                }
                break;
            case Key.S:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    // 保存项目
                    e.Handled = true;
                }
                break;
        }
    }

    private void ProgressSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
    {
        _viewModel.IsSeeking = true;
        _viewModel.PauseCommand.Execute(null);
    }

    private void ProgressSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        _viewModel.IsSeeking = false;
        if (ProgressSlider.Value is double value)
        {
            _viewModel.SeekCommand.Execute(value);
        }
    }

    private void PrimaryVideoPlayer_MediaOpened(object sender, RoutedEventArgs e)
    {
        if (sender is MediaElement media && media.NaturalDuration.HasTimeSpan)
        {
            _viewModel.TotalTime = media.NaturalDuration.TimeSpan;
            _viewModel.TotalFrames = (int)(media.NaturalDuration.TimeSpan.TotalSeconds * 30);
        }
    }
}
