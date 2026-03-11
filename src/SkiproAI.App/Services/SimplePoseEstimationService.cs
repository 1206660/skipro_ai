using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 简化版姿态估计服务，优先保证功能可用，先使用模拟数据
/// </summary>
public class SimplePoseEstimationService : IPoseEstimationService
{
    // 关键点名称
    private readonly string[] _landmarkNames =
    {
        "Nose", "Left Eye", "Right Eye", "Left Ear", "Right Ear",
        "Left Shoulder", "Right Shoulder", "Left Elbow", "Right Elbow",
        "Left Wrist", "Right Wrist", "Left Hip", "Right Hip",
        "Left Knee", "Right Knee", "Left Ankle", "Right Ankle"
    };

    public Task InitializeAsync()
    {
        // 简化版不需要加载模型
        return Task.CompletedTask;
    }

    public async Task<FramePoseResult> AnalyzeFrameAsync(Bitmap frame, int frameNumber, TimeSpan timestamp)
    {
        return await Task.Run(() =>
        {
            var result = new FramePoseResult
            {
                FrameNumber = frameNumber,
                Timestamp = timestamp
            };

            // 生成模拟姿态数据
            result.Landmarks = GenerateMockLandmarks(frame.Width, frame.Height, frameNumber);
            
            return result;
        });
    }

    public async IAsyncEnumerable<FramePoseResult> AnalyzeVideoAsync(VideoSource video, IProgress<double> progress, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (int i = 0; i < Math.Min(300, video.TotalFrames); i++) // 简化：最多处理300帧，加快速度
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            var poseResult = new FramePoseResult
            {
                FrameNumber = i,
                Timestamp = TimeSpan.FromSeconds(i / video.Fps),
                Landmarks = GenerateMockLandmarks(video.Width, video.Height, i)
            };
            
            yield return poseResult;
            
            progress?.Report((double)(i + 1) / Math.Min(300, video.TotalFrames) * 100);
            await Task.Delay(1, cancellationToken);
        }
    }

    public SkiMetrics CalculateMetrics(FramePoseResult poseResult, SkiMetrics? previousMetrics = null)
    {
        var frame = poseResult.FrameNumber;
        var metrics = new SkiMetrics
        {
            FrameNumber = frame,
            Timestamp = poseResult.Timestamp,
            
            // 生成有变化趋势的模拟数据
            SpeedKmh = Math.Round(50 + Math.Sin(frame * 0.02) * 20 + Random.Shared.NextDouble() * 5, 1),
            EdgeAngle = Math.Round(10 + Math.Sin(frame * 0.03) * 15 + Random.Shared.NextDouble() * 3, 1),
            GForce = Math.Round(1 + Math.Cos(frame * 0.025) * 0.8 + Random.Shared.NextDouble() * 0.2, 1),
            
            KneeAngle = Math.Round(135 + Math.Sin(frame * 0.015) * 20 + Random.Shared.NextDouble() * 5, 1),
            HipAngle = Math.Round(90 + Math.Sin(frame * 0.02) * 15 + Random.Shared.NextDouble() * 4, 1),
            ShoulderAngle = Math.Round(10 + Math.Cos(frame * 0.018) * 8 + Random.Shared.NextDouble() * 3, 1),
            
            BalanceScore = Math.Clamp(80 + Math.Sin(frame * 0.03) * 15 + Random.Shared.NextDouble() * 5, 0, 100),
            PostureScore = Math.Clamp(75 + Math.Cos(frame * 0.022) * 20 + Random.Shared.NextDouble() * 5, 0, 100)
        };

        return metrics;
    }

    public void Shutdown()
    {
        // 简化版不需要释放资源
    }

    private List<PoseLandmark> GenerateMockLandmarks(int width, int height, int frameNumber)
    {
        var landmarks = new List<PoseLandmark>();
        var centerX = width / 2f;
        var centerY = height / 2f;
        var time = frameNumber * 0.05f;

        // 生成17个关键点的模拟数据
        for (int i = 0; i < 17; i++)
        {
            var x = centerX + (float)Math.Sin(time + i * 0.3) * 60 + Random.Shared.NextSingle() * 15;
            var y = centerY + (float)Math.Cos(time + i * 0.2) * 100 + Random.Shared.NextSingle() * 15;
            var z = (float)Random.Shared.NextDouble() * 100 - 50;
            
            landmarks.Add(new PoseLandmark
            {
                Index = i,
                Name = _landmarkNames[i],
                Position = new System.Numerics.Vector3(x, y, z),
                Visibility = 0.8f + Random.Shared.NextSingle() * 0.2f,
                Presence = 0.9f
            });
        }

        return landmarks;
    }
}
