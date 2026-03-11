using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 姿态估计服务接口
/// </summary>
public interface IPoseEstimationService
{
    /// <summary>
    /// 初始化MediaPipe姿态估计模型
    /// </summary>
    Task InitializeAsync();
    
    /// <summary>
    /// 分析单帧图像的姿态
    /// </summary>
    Task<FramePoseResult> AnalyzeFrameAsync(Bitmap frame, int frameNumber, TimeSpan timestamp);
    
    /// <summary>
    /// 批量分析视频的所有帧
    /// </summary>
    IAsyncEnumerable<FramePoseResult> AnalyzeVideoAsync(VideoSource video, IProgress<double> progress, CancellationToken cancellationToken);
    
    /// <summary>
    /// 从姿态结果计算滑雪指标
    /// </summary>
    SkiMetrics CalculateMetrics(FramePoseResult poseResult, SkiMetrics? previousMetrics = null);
    
    /// <summary>
    /// 释放模型资源
    /// </summary>
    void Shutdown();
}
