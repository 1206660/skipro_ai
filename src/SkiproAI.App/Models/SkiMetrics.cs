using System;
using System.Collections.Generic;

namespace SkiproAI.App.Models;

/// <summary>
/// 滑雪运动指标数据
/// </summary>
public class SkiMetrics
{
    public int FrameNumber { get; set; }
    public TimeSpan Timestamp { get; set; }
    
    // 基础指标
    public double SpeedKmh { get; set; }
    public double EdgeAngle { get; set; }
    public double GForce { get; set; }
    public double VerticalDrop { get; set; }
    public double DistanceTraveled { get; set; }
    
    // 姿态指标
    public double KneeAngle { get; set; }
    public double HipAngle { get; set; }
    public double ShoulderAngle { get; set; }
    public double BalanceScore { get; set; }
    public double PostureScore { get; set; }
    
    // 派生指标
    public double TurnRadius { get; set; }
    public double CarvingEfficiency { get; set; }
    public double EnergyConsumption { get; set; }
}

/// <summary>
/// 项目会话数据
/// </summary>
public class ProjectSession
{
    public string ProjectName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastModifiedAt { get; set; }
    
    public string PrimaryVideoPath { get; set; } = string.Empty;
    public string SecondaryVideoPath { get; set; } = string.Empty;
    public double SyncOffsetMs { get; set; }
    
    public List<SkiMetrics> FrameMetrics { get; set; } = [];
    public List<FramePoseResult> PoseResults { get; set; } = [];
    public Dictionary<string, object> Settings { get; set; } = [];
}
