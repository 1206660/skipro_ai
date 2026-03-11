using System;
using System.Drawing;
using System.Threading.Tasks;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 视频解码服务接口
/// </summary>
public interface IVideoDecoderService
{
    /// <summary>
    /// 加载视频文件
    /// </summary>
    Task<VideoSource> LoadVideoAsync(string filePath, string displayName);
    
    /// <summary>
    /// 读取指定帧
    /// </summary>
    Task<Bitmap?> ReadFrameAsync(VideoSource video, int frameNumber);
    
    /// <summary>
    /// 读取当前帧的下一帧
    /// </summary>
    Task<Bitmap?> ReadNextFrameAsync(VideoSource video);
    
    /// <summary>
    /// 读取当前帧的上一帧
    /// </summary>
    Task<Bitmap?> ReadPreviousFrameAsync(VideoSource video);
    
    /// <summary>
    /// 跳转到指定时间
    /// </summary>
    Task<Bitmap?> SeekToTimeAsync(VideoSource video, TimeSpan time);
    
    /// <summary>
    /// 释放视频资源
    /// </summary>
    void UnloadVideo(VideoSource video);
}
