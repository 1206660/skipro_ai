using System;
using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SkiproAI.App.Models;
using SkiproAI.App.Services;

namespace SkiproAI.App;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IVideoDecoderService _videoDecoderService;
    private readonly IOverlayRendererService _overlayRendererService;
    
    public MainWindow(MainWindowViewModel viewModel, 
        IVideoDecoderService videoDecoderService,
        IOverlayRendererService overlayRendererService)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        _videoDecoderService = videoDecoderService;
        _overlayRendererService = overlayRendererService;
        
        // 初始化渲染选项
        _overlayRendererService.SetRenderOptions(
            ShowPoseCheckBox.IsChecked ?? true, 
            ShowMetricsCheckBox.IsChecked ?? true, 
            false);
    }

    private void OpenPrimaryButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "Video Files|*.mp4;*.avi;*.mov;*.mkv|All Files|*.*",
            Title = "Select Primary Video File"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            _viewModel.LoadPrimaryVideo(openFileDialog.FileName);
            UpdateUI();
        }
    }

    private void OpenSecondaryButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "Video Files|*.mp4;*.avi;*.mov;*.mkv|All Files|*.*",
            Title = "Select Secondary Video File"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            _viewModel.LoadSecondaryVideo(openFileDialog.FileName);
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

    private async void AnalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        AnalyzeButton.IsEnabled = false;
        try
        {
            await _viewModel.RunPoseAnalysisAsync();
            UpdateUI();
            MessageBox.Show("Analysis completed successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Analysis failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            AnalyzeButton.IsEnabled = true;
        }
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        var exportMenu = new ContextMenu();
        
        var exportVideoItem = new MenuItem { Header = "Export Video with Overlay" };
        exportVideoItem.Click += ExportVideoItem_Click;
        exportMenu.Items.Add(exportVideoItem);
        
        var exportCsvItem = new MenuItem { Header = "Export Data (CSV)" };
        exportCsvItem.Click += ExportCsvItem_Click;
        exportMenu.Items.Add(exportCsvItem);
        
        var exportReportItem = new MenuItem { Header = "Export Analysis Report (PDF)" };
        exportReportItem.Click += ExportReportItem_Click;
        exportMenu.Items.Add(exportReportItem);
        
        var saveProjectItem = new MenuItem { Header = "Save Project" };
        saveProjectItem.Click += SaveProjectItem_Click;
        exportMenu.Items.Add(saveProjectItem);
        
        exportMenu.IsOpen = true;
    }

    private async void ExportVideoItem_Click(object sender, RoutedEventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Filter = "MP4 Video|*.mp4|All Files|*.*",
            Title = "Export Video",
            FileName = $"{_viewModel.CurrentProject?.ProjectName ?? "ski_analysis"}_output.mp4"
        };

        if (saveFileDialog.ShowDialog() == true)
        {
            try
            {
                var progress = new Progress<double>(p =>
                {
                    // 这里可以添加进度条显示
                    Title = $"Skipro AI - Exporting... {p:F0}%";
                });

                await _viewModel.ExportVideoAsync(saveFileDialog.FileName, progress);
                Title = "Skipro AI - v1.0";
                MessageBox.Show("Video exported successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Title = "Skipro AI - v1.0";
                MessageBox.Show($"Export failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void ExportCsvItem_Click(object sender, RoutedEventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Filter = "CSV File|*.csv|All Files|*.*",
            Title = "Export CSV Data",
            FileName = $"{_viewModel.CurrentProject?.ProjectName ?? "ski_analysis"}_data.csv"
        };

        if (saveFileDialog.ShowDialog() == true)
        {
            try
            {
                await _viewModel.ExportCsvAsync(saveFileDialog.FileName);
                MessageBox.Show("CSV data exported successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void ExportReportItem_Click(object sender, RoutedEventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Filter = "PDF Document|*.pdf|HTML Document|*.html|All Files|*.*",
            Title = "Export Analysis Report",
            FileName = $"{_viewModel.CurrentProject?.ProjectName ?? "ski_analysis"}_report.pdf"
        };

        if (saveFileDialog.ShowDialog() == true)
        {
            try
            {
                var format = Path.GetExtension(saveFileDialog.FileName).TrimStart('.').ToLower();
                await _viewModel.ExportReportAsync(saveFileDialog.FileName, format);
                MessageBox.Show("Report exported successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void SaveProjectItem_Click(object sender, RoutedEventArgs e)
    {
        var saveFileDialog = new SaveFileDialog
        {
            Filter = "Skipro Project|*.skipro|All Files|*.*",
            Title = "Save Project",
            FileName = $"{_viewModel.CurrentProject?.ProjectName ?? "ski_analysis"}.skipro"
        };

        if (saveFileDialog.ShowDialog() == true)
        {
            try
            {
                await _viewModel.SaveProjectAsync(saveFileDialog.FileName);
                MessageBox.Show("Project saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Save failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void OverlayOptions_Changed(object sender, RoutedEventArgs e)
    {
        _overlayRendererService.SetRenderOptions(
            ShowPoseCheckBox.IsChecked ?? true, 
            ShowMetricsCheckBox.IsChecked ?? true, 
            false);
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
                    OpenPrimaryButton_Click(sender, e);
                    e.Handled = true;
                }
                break;
            case Key.S:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    SaveProjectItem_Click(sender, e);
                    e.Handled = true;
                }
                break;
            case Key.E:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    ExportButton_Click(sender, e);
                    e.Handled = true;
                }
                break;
            case Key.A:
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    AnalyzeButton_Click(sender, e);
                    e.Handled = true;
                }
                break;
        }
    }

    internal void UpdateUI()
    {
        if (_viewModel.PrimaryVideo?.CurrentFrame != null)
        {
            // 应用叠加层
            var frame = _viewModel.PrimaryVideo.CurrentFrame;
            
            if (_viewModel.CurrentPoseResult != null && (ShowPoseCheckBox.IsChecked ?? false))
            {
                frame = _overlayRendererService.RenderPoseOverlay(frame, _viewModel.CurrentPoseResult);
            }
            
            if (_viewModel.CurrentMetrics != null && (ShowMetricsCheckBox.IsChecked ?? false))
            {
                frame = _overlayRendererService.RenderMetricsOverlay(frame, _viewModel.CurrentMetrics);
            }
            
            PrimaryVideoImage.Source = BitmapToImageSource(frame);
        }

        if (_viewModel.SecondaryVideo?.CurrentFrame != null)
        {
            SecondaryVideoImage.Source = BitmapToImageSource(_viewModel.SecondaryVideo.CurrentFrame);
        }

        ProgressSlider.Value = _viewModel.Progress;
        TimeText.Text = $"{FormatTime(_viewModel.CurrentTime)} / {FormatTime(_viewModel.TotalTime)}";
        
        if (_viewModel.CurrentMetrics != null)
        {
            SpeedText.Text = $"{_viewModel.CurrentMetrics.SpeedKmh:F1} km/h";
            AngleText.Text = $"{_viewModel.CurrentMetrics.EdgeAngle:F1}°";
            GForceText.Text = $"{_viewModel.CurrentMetrics.GForce:F1} G";
            KneeAngleText.Text = $"{_viewModel.CurrentMetrics.KneeAngle:F1}°";
            HipAngleText.Text = $"{_viewModel.CurrentMetrics.HipAngle:F1}°";
            ShoulderAngleText.Text = $"{_viewModel.CurrentMetrics.ShoulderAngle:F1}°";
            BalanceBar.Value = _viewModel.CurrentMetrics.BalanceScore;
            BalanceText.Text = $"{_viewModel.CurrentMetrics.BalanceScore:F0} / 100";
            PostureBar.Value = _viewModel.CurrentMetrics.PostureScore;
            PostureText.Text = $"{_viewModel.CurrentMetrics.PostureScore:F0} / 100";
        }
        
        FrameText.Text = $"{_viewModel.CurrentFrameNumber} / {_viewModel.TotalFrames}";
        
        // 更新图表
        _viewModel.UpdateCharts(SpeedAnglePlot, PosturePlot);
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
