using System;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace SkiproAI.App.Services;

/// <summary>
/// 简化版视频播放服务接口，使用WPF原生MediaElement实现
/// </summary>
public interface IVideoPlaybackService
{
    /// <summary>
    /// 设置MediaElement控件
    /// </summary>
    void SetMediaElements(MediaElement primary, MediaElement secondary);
    
    /// <summary>
    /// 加载视频文件
    /// </summary>
    Task LoadVideoAsync(string filePath, bool isPrimary);
    
    /// <summary>
    /// 播放视频
    /// </summary>
    void Play();
    
    /// <summary>
    /// 暂停视频
    /// </summary>
    void Pause();
    
    /// <summary>
    /// 跳转到指定时间
    /// </summary>
    void SeekTo(TimeSpan time);
    
    /// <summary>
    /// 跳转到下一帧
    /// </summary>
    void NextFrame();
    
    /// <summary>
    /// 跳转到上一帧
    /// </summary>
    void PreviousFrame();
    
    /// <summary>
    /// 设置播放速度
    /// </summary>
    void SetSpeed(double speed);
    
    /// <summary>
    /// 获取当前播放时间
    /// </summary>
    TimeSpan CurrentTime { get; }
    
    /// <summary>
    /// 获取视频总时长
    /// </summary>
    TimeSpan TotalDuration { get; }
    
    /// <summary>
    /// 是否正在播放
    /// </summary>
    bool IsPlaying { get; }
    
    /// <summary>
    /// 播放状态变更事件
    /// </summary>
    event EventHandler? PlaybackStateChanged;
}
