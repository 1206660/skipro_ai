using System.Drawing;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 数据叠加渲染服务接口
/// </summary>
public interface IOverlayRendererService
{
    /// <summary>
    /// 在视频帧上叠加姿态关键点
    /// </summary>
    Bitmap RenderPoseOverlay(Bitmap frame, FramePoseResult poseResult, bool drawSkeleton = true, bool drawLandmarks = true);
    
    /// <summary>
    /// 在视频帧上叠加实时数据指标
    /// </summary>
    Bitmap RenderMetricsOverlay(Bitmap frame, SkiMetrics metrics);
    
    /// <summary>
    /// 在视频帧上叠加对比分析数据
    /// </summary>
    Bitmap RenderComparisonOverlay(Bitmap frame, SkiMetrics currentMetrics, SkiMetrics referenceMetrics);
    
    /// <summary>
    /// 渲染双视频同步对比叠加层
    /// </summary>
    Bitmap RenderDualVideoOverlay(Bitmap primaryFrame, Bitmap secondaryFrame, FramePoseResult? primaryPose = null, FramePoseResult? secondaryPose = null);
    
    /// <summary>
    /// 设置渲染配置
    /// </summary>
    void SetRenderOptions(bool showPose, bool showMetrics, bool showComparison);
}
