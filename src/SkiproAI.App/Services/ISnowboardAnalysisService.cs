using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 双板专项分析服务接口
/// </summary>
public interface ISnowboardAnalysisService
{
    /// <summary>
    /// 分析双板滑雪姿态
    /// </summary>
    Task<SnowboardMetrics> AnalyzeSnowboardPoseAsync(
        FramePoseResult frameResult, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 批量分析双板滑雪视频
    /// </summary>
    IAsyncEnumerable<SnowboardMetrics> AnalyzeSnowboardVideoAsync(
        VideoInfo videoInfo,
        IProgress<double> progress,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// 计算双板平行度
    /// </summary>
    double CalculateParallelismScore(SnowboardMetrics metrics);
    
    /// <summary>
    /// 计算双板同步度
    /// </summary>
    double CalculateSynchronizationScore(List<SnowboardMetrics> recentMetrics);
    
    /// <summary>
    /// 检测转弯阶段
    /// </summary>
    SnowboardTurnPhase DetectTurnPhase(SnowboardMetrics current, SnowboardMetrics? previous);
    
    /// <summary>
    /// 评估整体双板技术
    /// </summary>
    double EvaluateOverallSnowboardScore(SnowboardMetrics metrics);
}
