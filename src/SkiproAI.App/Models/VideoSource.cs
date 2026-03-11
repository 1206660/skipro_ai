using System;
using System.Drawing;
using FFmpeg.AutoGen;

namespace SkiproAI.App.Models;

/// <summary>
/// 视频源模型，封装单个视频的所有信息
/// </summary>
public class VideoSource : IDisposable
{
    public string FilePath { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public double Fps { get; set; }
    public int TotalFrames { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public int CurrentFrameNumber { get; set; }
    public Bitmap? CurrentFrame { get; set; }
    
    // FFmpeg内部字段
    internal IntPtr FormatContext = IntPtr.Zero;
    internal IntPtr CodecContext = IntPtr.Zero;
    internal int VideoStreamIndex = -1;
    internal IntPtr ConvertContext = IntPtr.Zero;
    internal IntPtr RgbFrame = IntPtr.Zero;
    internal byte[] RgbBuffer = Array.Empty<byte>();
    
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void Dispose(bool disposing)
    {
        if (disposing)
        {
            CurrentFrame?.Dispose();
        }
        
        // 暂时简化释放逻辑，后续完善FFmpeg集成
        if (ConvertContext != IntPtr.Zero)
        {
            ConvertContext = IntPtr.Zero;
        }
        
        if (RgbFrame != IntPtr.Zero)
        {
            RgbFrame = IntPtr.Zero;
        }
        
        if (CodecContext != IntPtr.Zero)
        {
            CodecContext = IntPtr.Zero;
        }
        
        if (FormatContext != IntPtr.Zero)
        {
            FormatContext = IntPtr.Zero;
        }
    }

    ~VideoSource()
    {
        Dispose(false);
    }
}
