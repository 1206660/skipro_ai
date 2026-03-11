using System;

namespace SkiproAI.App.Models;

/// <summary>
/// 简化版视频信息模型
/// </summary>
public class VideoInfo
{
    public string FilePath { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public double Fps { get; set; } = 30.0;
    public TimeSpan TotalDuration { get; set; }
    public int TotalFrames => (int)(TotalDuration.TotalSeconds * Fps);
}
