using System;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace SkiproAI.App.Services;

/// <summary>
/// 简化版视频播放服务，使用WPF原生MediaElement实现
/// </summary>
public class SimpleVideoPlaybackService : IVideoPlaybackService
{
    private MediaElement? _primaryMediaElement;
    private MediaElement? _secondaryMediaElement;
    private bool _isPlaying;
    private double _speed = 1.0;

    public TimeSpan CurrentTime => _primaryMediaElement?.Position ?? TimeSpan.Zero;
    public TimeSpan TotalDuration 
    {
        get 
        {
            if (_primaryMediaElement == null || !_primaryMediaElement.NaturalDuration.HasTimeSpan)
                return TimeSpan.Zero;
            return _primaryMediaElement.NaturalDuration.TimeSpan;
        }
    }
    public bool IsPlaying => _isPlaying;

    public event EventHandler? PlaybackStateChanged;

    public void SetMediaElements(MediaElement primary, MediaElement secondary)
    {
        _primaryMediaElement = primary;
        _secondaryMediaElement = secondary;
        
        if (_primaryMediaElement != null)
        {
            _primaryMediaElement.MediaEnded += (s, e) => 
            {
                _isPlaying = false;
                PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
            };
        }
    }

    public async Task LoadVideoAsync(string filePath, bool isPrimary)
    {
        var mediaElement = isPrimary ? _primaryMediaElement : _secondaryMediaElement;
        if (mediaElement == null) return;

        await App.Current.Dispatcher.InvokeAsync(() =>
        {
            mediaElement.Source = new Uri(filePath);
            mediaElement.LoadedBehavior = MediaState.Manual;
            mediaElement.UnloadedBehavior = MediaState.Manual;
            mediaElement.SpeedRatio = _speed;
            mediaElement.Play();
            mediaElement.Pause();
            mediaElement.Position = TimeSpan.Zero;
        });
    }

    public void Play()
    {
        if (_primaryMediaElement == null || _secondaryMediaElement == null) return;
        
        App.Current.Dispatcher.InvokeAsync(() =>
        {
            _primaryMediaElement.Play();
            _secondaryMediaElement.Play();
            _isPlaying = true;
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    public void Pause()
    {
        if (_primaryMediaElement == null || _secondaryMediaElement == null) return;
        
        App.Current.Dispatcher.InvokeAsync(() =>
        {
            _primaryMediaElement.Pause();
            _secondaryMediaElement.Pause();
            _isPlaying = false;
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    public void SeekTo(TimeSpan time)
    {
        if (_primaryMediaElement == null || _secondaryMediaElement == null) return;
        
        App.Current.Dispatcher.InvokeAsync(() =>
        {
            _primaryMediaElement.Position = time;
            _secondaryMediaElement.Position = time;
        });
    }

    public void NextFrame()
    {
        SeekTo(CurrentTime + TimeSpan.FromSeconds(1/30.0));
    }

    public void PreviousFrame()
    {
        SeekTo(CurrentTime - TimeSpan.FromSeconds(1/30.0));
    }

    public void SetSpeed(double speed)
    {
        _speed = Math.Clamp(speed, 0.1, 10.0);
        
        if (_primaryMediaElement == null || _secondaryMediaElement == null) return;
        
        App.Current.Dispatcher.InvokeAsync(() =>
        {
            _primaryMediaElement.SpeedRatio = _speed;
            _secondaryMediaElement.SpeedRatio = _speed;
        });
    }
}
