using System;
using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using FFmpeg.AutoGen;
using Microsoft.Win32;

namespace SkiproAI.App;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private MainWindowViewModel _viewModel;
    
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        
        // 初始化FFmpeg
        ffmpeg.av_register_all();
        ffmpeg.avformat_network_init();
    }

    private void OpenButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "Video Files|*.mp4;*.avi;*.mov;*.mkv|All Files|*.*",
            Title = "Select Video File"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            _viewModel.LoadVideo(openFileDialog.FileName);
            UpdateUI();
        }
    }

    private void PlayPauseButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.TogglePlayPause();
        PlayPauseButton.Content = _viewModel.IsPlaying ? "⏸️ Pause" : "▶️ Play";
    }

    private void PrevFrameButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.PreviousFrame();
        UpdateUI();
    }

    private void NextFrameButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.NextFrame();
        UpdateUI();
    }

    private void ProgressSlider_DragStarted(object sender, DragStartedEventArgs e)
    {
        _viewModel.IsSeeking = true;
    }

    private void ProgressSlider_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        _viewModel.SeekToPosition(ProgressSlider.Value);
        _viewModel.IsSeeking = false;
        UpdateUI();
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
                    OpenButton_Click(sender, e);
                    e.Handled = true;
                }
                break;
        }
    }

    private void UpdateUI()
    {
        if (_viewModel.CurrentFrame != null)
        {
            VideoImage.Source = BitmapToImageSource(_viewModel.CurrentFrame);
        }

        ProgressSlider.Value = _viewModel.Progress;
        TimeText.Text = $"{FormatTime(_viewModel.CurrentTime)} / {FormatTime(_viewModel.TotalTime)}";
        SpeedText.Text = $"{_viewModel.Speed:F1} km/h";
        AngleText.Text = $"{_viewModel.Angle:F1}°";
        GForceText.Text = $"{_viewModel.GForce:F1} G";
        FrameText.Text = $"{_viewModel.CurrentFrameNumber} / {_viewModel.TotalFrames}";
    }

    private string FormatTime(TimeSpan time)
    {
        return time.ToString(@"hh\:mm\:ss");
    }

    private BitmapImage BitmapToImageSource(System.Drawing.Bitmap bitmap)
    {
        using (var memory = new MemoryStream())
        {
            bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Bmp);
            memory.Position = 0;
            var bitmapImage = new BitmapImage();
            bitmapImage.BeginInit();
            bitmapImage.StreamSource = memory;
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImage.EndInit();
            bitmapImage.Freeze();
            return bitmapImage;
        }
    }
}
