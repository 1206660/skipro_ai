using System;
using System.Collections.Generic;
using System.Numerics;

namespace SkiproAI.App.Models;

/// <summary>
/// 姿态关键点数据模型
/// </summary>
public class PoseLandmark
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public Vector3 Position { get; set; }
    public float Visibility { get; set; }
    public float Presence { get; set; }
}

/// <summary>
/// 帧姿态分析结果
/// </summary>
public class FramePoseResult
{
    public int FrameNumber { get; set; }
    public TimeSpan Timestamp { get; set; }
    public List<PoseLandmark> Landmarks { get; set; } = [];
    public Dictionary<string, double> CalculatedMetrics { get; set; } = [];
}
