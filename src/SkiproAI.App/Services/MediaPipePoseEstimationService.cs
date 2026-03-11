using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// MediaPipe姿态估计服务实现（使用ONNX Runtime）
/// </summary>
public class MediaPipePoseEstimationService : IPoseEstimationService
{
    private InferenceSession? _poseSession;
    private readonly string[] _landmarkNames =
    {
        "Nose", "Left Eye Inner", "Left Eye", "Left Eye Outer", "Right Eye Inner", "Right Eye", "Right Eye Outer",
        "Left Ear", "Right Ear", "Mouth Left", "Mouth Right", "Left Shoulder", "Right Shoulder", "Left Elbow",
        "Right Elbow", "Left Wrist", "Right Wrist", "Left Pinky", "Right Pinky", "Left Index", "Right Index",
        "Left Thumb", "Right Thumb", "Left Hip", "Right Hip", "Left Knee", "Right Knee", "Left Ankle", "Right Ankle",
        "Left Heel", "Right Heel", "Left Foot Index", "Right Foot Index"
    };

    // 关键点连接关系（骨骼）
    private readonly (int from, int to)[] _skeletonConnections =
    {
        (11, 12), (11, 13), (13, 15), (12, 14), (14, 16), (11, 23), (12, 24), (23, 24),
        (23, 25), (24, 26), (25, 27), (26, 28), (27, 29), (28, 30), (29, 31), (30, 32)
    };

    public async Task InitializeAsync()
    {
        await Task.Run(() =>
        {
            // 加载ONNX模型（这里假设模型文件已经嵌入或放在指定路径）
            var modelPath = Path.Combine(AppContext.BaseDirectory, "Models", "pose_landmark_full.onnx");
            if (File.Exists(modelPath))
            {
                _poseSession = new InferenceSession(modelPath);
            }
            else
            {
                // 如果没有模型文件，使用模拟实现
                System.Diagnostics.Debug.WriteLine("Pose estimation model not found, using mock implementation");
            }
        });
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

            if (_poseSession != null)
            {
                // 实际推理实现
                result.Landmarks = RunPoseInference(frame);
            }
            else
            {
                // 模拟姿态数据（开发阶段使用）
                result.Landmarks = GenerateMockLandmarks(frame.Width, frame.Height);
            }

            return result;
        });
    }

    public async IAsyncEnumerable<FramePoseResult> AnalyzeVideoAsync(VideoSource video, IProgress<double> progress, CancellationToken cancellationToken)
    {
        for (int i = 0; i < video.TotalFrames; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            var frame = await ReadFrameInternal(video, i);
            if (frame != null)
            {
                var poseResult = await AnalyzeFrameAsync(frame, i, TimeSpan.FromSeconds(i / video.Fps));
                yield return poseResult;
            }
            
            progress.Report((double)(i + 1) / video.TotalFrames * 100);
        }
    }

    public SkiMetrics CalculateMetrics(FramePoseResult poseResult, SkiMetrics? previousMetrics = null)
    {
        var metrics = new SkiMetrics
        {
            FrameNumber = poseResult.FrameNumber,
            Timestamp = poseResult.Timestamp
        };

        if (poseResult.Landmarks.Count >= 33)
        {
            // 计算角度
            metrics.KneeAngle = CalculateAngle(
                poseResult.Landmarks[23].Position, // 左髋
                poseResult.Landmarks[25].Position, // 左膝
                poseResult.Landmarks[27].Position); // 左踝

            metrics.HipAngle = CalculateAngle(
                poseResult.Landmarks[11].Position, // 左肩
                poseResult.Landmarks[23].Position, // 左髋
                poseResult.Landmarks[25].Position); // 左膝

            metrics.ShoulderAngle = CalculateAngle(
                poseResult.Landmarks[11].Position, // 左肩
                poseResult.Landmarks[12].Position, // 右肩
                poseResult.Landmarks[24].Position); // 右髋

            // 计算平衡得分
            var leftHip = poseResult.Landmarks[23].Position;
            var rightHip = poseResult.Landmarks[24].Position;
            var centerHipX = (leftHip.X + rightHip.X) / 2;
            var leftAnkle = poseResult.Landmarks[27].Position;
            var rightAnkle = poseResult.Landmarks[28].Position;
            var centerAnkleX = (leftAnkle.X + rightAnkle.X) / 2;
            metrics.BalanceScore = 100 - Math.Abs(centerHipX - centerAnkleX) * 100;

            // 姿态得分
            metrics.PostureScore = (100 - Math.Abs(metrics.KneeAngle - 135) / 2) * 0.4 +
                                  (100 - Math.Abs(metrics.HipAngle - 90) / 2) * 0.3 +
                                  metrics.BalanceScore * 0.3;

            // 模拟其他指标
            var baseSpeed = 50 + Math.Sin(poseResult.FrameNumber * 0.01) * 20;
            metrics.SpeedKmh = Math.Round(baseSpeed + Random.Shared.NextDouble() * 5, 1);
            metrics.EdgeAngle = Math.Round(10 + Math.Sin(poseResult.FrameNumber * 0.02) * 15, 1);
            metrics.GForce = Math.Round(1 + Math.Cos(poseResult.FrameNumber * 0.015) * 0.8, 1);
        }
        else
        {
            // 没有检测到关键点时使用默认值
            metrics.SpeedKmh = 0;
            metrics.EdgeAngle = 0;
            metrics.GForce = 0;
            metrics.KneeAngle = 0;
            metrics.HipAngle = 0;
            metrics.ShoulderAngle = 0;
            metrics.BalanceScore = 0;
            metrics.PostureScore = 0;
        }

        return metrics;
    }

    public void Shutdown()
    {
        _poseSession?.Dispose();
    }

    private List<PoseLandmark> RunPoseInference(Bitmap frame)
    {
        var landmarks = new List<PoseLandmark>();
        
        // 预处理图像：调整大小到256x256，归一化
        var resized = new Bitmap(frame, new Size(256, 256));
        var inputData = PreprocessImage(resized);
        
        // 构建输入张量
        var inputTensor = new DenseTensor<float>(inputData, new[] { 1, 3, 256, 256 });
        var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("input", inputTensor) };
        
        // 运行推理
        using var results = _poseSession!.Run(inputs);
        
        // 解析输出
        var output = results.First().AsTensor<float>();
        for (int i = 0; i < 33; i++)
        {
            var x = output[0, i * 5 + 0] / 256f * frame.Width;
            var y = output[0, i * 5 + 1] / 256f * frame.Height;
            var z = output[0, i * 5 + 2] / 256f * frame.Width;
            var visibility = output[0, i * 5 + 3];
            var presence = output[0, i * 5 + 4];
            
            landmarks.Add(new PoseLandmark
            {
                Index = i,
                Name = _landmarkNames[i],
                Position = new System.Numerics.Vector3(x, y, z),
                Visibility = visibility,
                Presence = presence
            });
        }
        
        return landmarks;
    }

    private float[] PreprocessImage(Bitmap bitmap)
    {
        var data = new float[3 * 256 * 256];
        var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var bmpData = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        
        IntPtr ptr = bmpData.Scan0;
        int bytes = Math.Abs(bmpData.Stride) * bitmap.Height;
        byte[] rgbValues = new byte[bytes];
        Marshal.Copy(ptr, rgbValues, 0, bytes);
        
        for (int y = 0; y < 256; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                int idx = (y * 256 + x) * 3;
                // BGR to RGB + 归一化到[-1, 1]
                data[0 * 256 * 256 + y * 256 + x] = (rgbValues[idx + 2] / 255f - 0.5f) * 2f;
                data[1 * 256 * 256 + y * 256 + x] = (rgbValues[idx + 1] / 255f - 0.5f) * 2f;
                data[2 * 256 * 256 + y * 256 + x] = (rgbValues[idx + 0] / 255f - 0.5f) * 2f;
            }
        }
        
        bitmap.UnlockBits(bmpData);
        return data;
    }

    private List<PoseLandmark> GenerateMockLandmarks(int width, int height)
    {
        var landmarks = new List<PoseLandmark>();
        var centerX = width / 2f;
        var centerY = height / 2f;
        var time = DateTime.Now.Millisecond / 1000f;

        for (int i = 0; i < 33; i++)
        {
            var x = centerX + (float)Math.Sin(time + i * 0.2) * 50 + Random.Shared.NextSingle() * 20;
            var y = centerY + (float)Math.Cos(time + i * 0.3) * 80 + Random.Shared.NextSingle() * 20;
            var z = (float)Random.Shared.NextDouble() * 100 - 50;
            
            landmarks.Add(new PoseLandmark
            {
                Index = i,
                Name = _landmarkNames[i],
                Position = new System.Numerics.Vector3(x, y, z),
                Visibility = 0.9f + Random.Shared.NextSingle() * 0.1f,
                Presence = 0.95f
            });
        }

        return landmarks;
    }

    private double CalculateAngle(System.Numerics.Vector3 a, System.Numerics.Vector3 b, System.Numerics.Vector3 c)
    {
        var ba = System.Numerics.Vector3.Normalize(a - b);
        var bc = System.Numerics.Vector3.Normalize(c - b);
        var dot = System.Numerics.Vector3.Dot(ba, bc);
        var angle = Math.Acos(Math.Clamp(dot, -1f, 1f)) * (180 / Math.PI);
        return Math.Round(angle, 1);
    }

    private async Task<Bitmap?> ReadFrameInternal(VideoSource video, int frameNumber)
    {
        // 这里简化实现，实际应该调用IVideoDecoderService
        await Task.Delay(1);
        return null;
    }
}
