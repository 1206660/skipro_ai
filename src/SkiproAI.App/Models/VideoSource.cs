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
    internal unsafe AVFormatContext* FormatContext = null;
    internal unsafe AVCodecContext* CodecContext = null;
    internal int VideoStreamIndex = -1;
    internal SwsContext* ConvertContext = null;
    internal AVFrame* RgbFrame = null;
    internal byte[] RgbBuffer = Array.Empty<byte>();
    
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private unsafe void Dispose(bool disposing)
    {
        if (disposing)
        {
            CurrentFrame?.Dispose();
        }
        
        if (ConvertContext != null)
        {
            ffmpeg.sws_freeContext(ConvertContext);
            ConvertContext = null;
        }
        
        if (RgbFrame != null)
        {
            ffmpeg.av_frame_free(&RgbFrame);
            RgbFrame = null;
        }
        
        if (CodecContext != null)
        {
            ffmpeg.avcodec_close(CodecContext);
            ffmpeg.avcodec_free_context(&CodecContext);
            CodecContext = null;
        }
        
        if (FormatContext != null)
        {
            ffmpeg.avformat_close_input(&FormatContext);
            FormatContext = null;
        }
    }

    ~VideoSource()
    {
        Dispose(false);
    }
}
