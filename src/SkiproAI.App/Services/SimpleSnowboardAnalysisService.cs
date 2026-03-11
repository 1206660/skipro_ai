using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 简化版双板专项分析服务 - Snowboarding specific analysis with mock data
/// </summary>
public class SimpleSnowboardAnalysisService : ISnowboardAnalysisService
{
    private readonly Random _random = new();
    private SnowboardMetrics? _previousMetrics;
    
    public Task<SnowboardMetrics> AnalyzeSnowboardPoseAsync(
        FramePoseResult frameResult, 
        CancellationToken cancellationToken = default)
    {
        var metrics = GenerateMockSnowboardMetrics(frameResult);
        _previousMetrics = metrics;
        return Task.FromResult(metrics);
    }
    
    public async IAsyncEnumerable<SnowboardMetrics> AnalyzeSnowboardVideoAsync(
        VideoInfo videoInfo,
        IProgress<double> progress,
        CancellationToken cancellationToken = default)
    {
        var totalFrames = videoInfo.TotalFrames > 0 ? videoInfo.TotalFrames : 900; // 默认30秒视频
        
        for (int i = 0; i < totalFrames; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            var frameResult = new FramePoseResult
            {
                FrameNumber = i,
                Timestamp = TimeSpan.FromSeconds(i / 30.0),
                Landmarks = new List<PoseLandmark>()
            };
            
            var metrics = await AnalyzeSnowboardPoseAsync(frameResult, cancellationToken);
            yield return metrics;
            
            progress.Report((i + 1.0) / totalFrames * 100);
            await Task.Delay(1, cancellationToken);
        }
    }
    
    public double CalculateParallelismScore(SnowboardMetrics metrics)
    {
        // 根据板角度差异计算平行度
        var angleDiff = Math.Abs(metrics.BoardAngleLeft - metrics.BoardAngleRight);
        var baseScore = Math.Max(0, 100 - angleDiff * 2);
        
        // 结合板间距调整
        var optimalDistance = 40.0; // 最优板间距40cm
        var distanceDiff = Math.Abs(metrics.BoardDistance - optimalDistance);
        var distancePenalty = Math.Min(20, distanceDiff * 0.5);
        
        return Math.Max(0, Math.Min(100, baseScore - distancePenalty));
    }
    
    public double CalculateSynchronizationScore(List<SnowboardMetrics> recentMetrics)
    {
        if (recentMetrics.Count < 10) return 80;
        
        // 计算最近帧的板角度变化同步性
        var leftChanges = new List<double>();
        var rightChanges = new List<double>();
        
        for (int i = 1; i < recentMetrics.Count; i++)
        {
            leftChanges.Add(recentMetrics[i].BoardAngleLeft - recentMetrics[i-1].BoardAngleLeft);
            rightChanges.Add(recentMetrics[i].BoardAngleRight - recentMetrics[i-1].BoardAngleRight);
        }
        
        // 计算变化的相关性（简化版）
        var correlation = CalculateCorrelation(leftChanges, rightChanges);
        return Math.Max(0, Math.Min(100, 70 + correlation * 30));
    }
    
    public SnowboardTurnPhase DetectTurnPhase(SnowboardMetrics current, SnowboardMetrics? previous)
    {
        if (previous == null) return SnowboardTurnPhase.Transition;
        
        var edgeChange = Math.Abs(current.BoardAngleAverage - previous.BoardAngleAverage);
        var edgeMagnitude = Math.Abs(current.BoardAngleAverage);
        
        if (edgeChange > 5 && edgeMagnitude < 10)
            return SnowboardTurnPhase.EdgeChange;
        if (edgeMagnitude > 20)
            return SnowboardTurnPhase.Carving;
        if (edgeChange > 3)
            return SnowboardTurnPhase.Initiation;
        if (edgeChange < 1 && edgeMagnitude < 5)
            return SnowboardTurnPhase.Exit;
        
        return SnowboardTurnPhase.Transition;
    }
    
    public double EvaluateOverallSnowboardScore(SnowboardMetrics metrics)
    {
        // 综合评分算法
        var weights = new Dictionary<string, double>
        {
            { nameof(metrics.ParallelismScore), 0.25 },
            { nameof(metrics.SynchronizationScore), 0.20 },
            { nameof(metrics.CarvingEfficiency), 0.20 },
            { nameof(metrics.BoardControlScore), 0.20 },
            { nameof(metrics.StanceStabilityScore), 0.15 }
        };
        
        var totalScore = 
            metrics.ParallelismScore * weights[nameof(metrics.ParallelismScore)] +
            metrics.SynchronizationScore * weights[nameof(metrics.SynchronizationScore)] +
            metrics.CarvingEfficiency * weights[nameof(metrics.CarvingEfficiency)] +
            metrics.BoardControlScore * weights[nameof(metrics.BoardControlScore)] +
            metrics.StanceStabilityScore * weights[nameof(metrics.StanceStabilityScore)];
        
        return Math.Max(0, Math.Min(100, totalScore));
    }
    
    #region Private Methods
    
    private SnowboardMetrics GenerateMockSnowboardMetrics(FramePoseResult frameResult)
    {
        var time = frameResult.Timestamp.TotalSeconds;
        
        // 生成周期性变化的板角度（模拟转弯）
        var baseAngle = Math.Sin(time * 0.5) * 25;
        var leftAngle = baseAngle + _random.NextDouble() * 5 - 2.5;
        var rightAngle = baseAngle + _random.NextDouble() * 5 - 2.5;
        
        // 板间距在35-45cm之间波动
        var boardDistance = 40 + Math.Sin(time * 0.3) * 5 + _random.NextDouble() * 2 - 1;
        
        // 压力分布
        var toeBase = 50 + Math.Sin(time * 0.8) * 30;
        var heelBase = 100 - toeBase;
        
        var metrics = new SnowboardMetrics
        {
            FrameNumber = frameResult.FrameNumber,
            Timestamp = frameResult.Timestamp,
            
            BoardAngleLeft = leftAngle,
            BoardAngleRight = rightAngle,
            BoardAngleAverage = (leftAngle + rightAngle) / 2,
            
            BoardDistance = boardDistance,
            
            ParallelismScore = 85 + _random.NextDouble() * 15 - 5,
            SynchronizationScore = 80 + _random.NextDouble() * 20 - 5,
            
            InsideBoardWeightRatio = 0.5 + Math.Sin(time * 0.5) * 0.3,
            OutsideBoardWeightRatio = 0.5 - Math.Sin(time * 0.5) * 0.3,
            
            ToePressureLeft = Math.Max(0, Math.Min(100, toeBase + _random.NextDouble() * 10 - 5)),
            ToePressureRight = Math.Max(0, Math.Min(100, toeBase + _random.NextDouble() * 10 - 5)),
            HeelPressureLeft = Math.Max(0, Math.Min(100, heelBase + _random.NextDouble() * 10 - 5)),
            HeelPressureRight = Math.Max(0, Math.Min(100, heelBase + _random.NextDouble() * 10 - 5)),
            
            CarvingEfficiency = 75 + _random.NextDouble() * 25 - 5,
            BoardControlScore = 80 + _random.NextDouble() * 20 - 5,
            StanceStabilityScore = 78 + _random.NextDouble() * 22 - 5
        };
        
        // 计算平行度和同步度
        metrics.ParallelismScore = CalculateParallelismScore(metrics);
        
        // 检测转弯阶段
        metrics.TurnPhase = DetectTurnPhase(metrics, _previousMetrics);
        
        // 检测立刃阶段
        metrics.EdgePhase = DetectEdgePhase(metrics);
        
        // 计算整体评分
        metrics.OverallSnowboardScore = EvaluateOverallSnowboardScore(metrics);
        
        return metrics;
    }
    
    private EdgeEngagementPhase DetectEdgePhase(SnowboardMetrics metrics)
    {
        var avgAngle = metrics.BoardAngleAverage;
        
        if (Math.Abs(avgAngle) < 5)
            return EdgeEngagementPhase.Flat;
        if (avgAngle > 10)
            return EdgeEngagementPhase.ToeEdge;
        if (avgAngle < -10)
            return EdgeEngagementPhase.HeelEdge;
        
        return EdgeEngagementPhase.Transition;
    }
    
    private double CalculateCorrelation(List<double> a, List<double> b)
    {
        if (a.Count != b.Count || a.Count == 0) return 0;
        
        var avgA = a.Average();
        var avgB = b.Average();
        
        double numerator = 0;
        double denomA = 0;
        double denomB = 0;
        
        for (int i = 0; i < a.Count; i++)
        {
            var diffA = a[i] - avgA;
            var diffB = b[i] - avgB;
            numerator += diffA * diffB;
            denomA += diffA * diffA;
            denomB += diffB * diffB;
        }
        
        var denom = Math.Sqrt(denomA * denomB);
        return denom == 0 ? 0 : numerator / denom;
    }
    
    #endregion
}
