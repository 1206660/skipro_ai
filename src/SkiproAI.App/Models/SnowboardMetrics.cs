using System;

namespace SkiproAI.App.Models;

/// <summary>
/// 双板滑雪专项指标 - Snowboarding specific metrics for advanced analysis
/// </summary>
public class SnowboardMetrics
{
    public int FrameNumber { get; set; }
    public TimeSpan Timestamp { get; set; }
    
    // ===== 双板专项指标 =====
    
    /// <summary>
    /// 雪板倾斜角 (Board Angle) - 相对于垂直方向的倾斜角度
    /// </summary>
    public double BoardAngleLeft { get; set; }  // 左板角度
    
    public double BoardAngleRight { get; set; } // 右板角度
    
    public double BoardAngleAverage { get; set; } // 平均板角度
    
    /// <summary>
    /// 板间距 (Board Distance) - 双板之间的距离（厘米）
    /// </summary>
    public double BoardDistance { get; set; }
    
    /// <summary>
    /// 平行度 (Parallelism) - 双板的平行程度评分 (0-100)
    /// </summary>
    public double ParallelismScore { get; set; }
    
    /// <summary>
    /// 同步度 (Synchronization) - 双板动作同步度评分 (0-100)
    /// </summary>
    public double SynchronizationScore { get; set; }
    
    // ===== 转弯分析 =====
    
    /// <summary>
    /// 转弯阶段 (Turn Phase)
    /// </summary>
    public SnowboardTurnPhase TurnPhase { get; set; }
    
    /// <summary>
    /// 立刃阶段 (Edge Engagement Phase)
    /// </summary>
    public EdgeEngagementPhase EdgePhase { get; set; }
    
    /// <summary>
    /// 内板/外板负重比例 (0-1)
    /// </summary>
    public double InsideBoardWeightRatio { get; set; }
    
    public double OutsideBoardWeightRatio { get; set; }
    
    // ===== 压力分布 =====
    
    /// <summary>
    /// 脚尖压力 (Toe Pressure) - 0-100
    /// </summary>
    public double ToePressureLeft { get; set; }
    
    public double ToePressureRight { get; set; }
    
    /// <summary>
    /// 脚跟压力 (Heel Pressure) - 0-100
    /// </summary>
    public double HeelPressureLeft { get; set; }
    
    public double HeelPressureRight { get; set; }
    
    // ===== 专项评分 =====
    
    /// <summary>
    /// 刻滑效率 (Carving Efficiency) - 0-100
    /// </summary>
    public double CarvingEfficiency { get; set; }
    
    /// <summary>
    /// 雪板控制评分 (Board Control Score) - 0-100
    /// </summary>
    public double BoardControlScore { get; set; }
    
    /// <summary>
    /// 站姿稳定性 (Stance Stability) - 0-100
    /// </summary>
    public double StanceStabilityScore { get; set; }
    
    /// <summary>
    /// 整体双板技术评分 (Overall Snowboard Technique Score) - 0-100
    /// </summary>
    public double OverallSnowboardScore { get; set; }
}

/// <summary>
/// 双板转弯阶段枚举
/// </summary>
public enum SnowboardTurnPhase
{
    Initiation,      // 发起阶段
    EdgeChange,      // 换刃阶段
    Carving,         // 刻滑阶段
    Exit,            // 出弯阶段
    Transition       // 过渡阶段
}

/// <summary>
/// 立刃阶段枚举
/// </summary>
public enum EdgeEngagementPhase
{
    Flat,            // 平板
    ToeEdge,         // 前刃
    HeelEdge,        // 后刃
    Transition       // 过渡
}
