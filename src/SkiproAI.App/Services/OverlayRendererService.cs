using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 数据叠加渲染服务实现
/// </summary>
public class OverlayRendererService : IOverlayRendererService
{
    private bool _showPose = true;
    private bool _showMetrics = true;
    private bool _showComparison = false;

    // 关键点颜色
    private readonly Brush _landmarkBrush = new SolidBrush(Color.FromArgb(200, 0, 255, 136));
    private readonly Pen _skeletonPen = new Pen(Color.FromArgb(180, 0, 170, 255), 3);
    private readonly Pen _comparisonPen = new Pen(Color.FromArgb(180, 255, 170, 0), 3);
    
    // 关键点连接关系（骨骼）
    private readonly (int from, int to)[] _skeletonConnections =
    {
        (11, 12), (11, 13), (13, 15), (12, 14), (14, 16), (11, 23), (12, 24), (23, 24),
        (23, 25), (24, 26), (25, 27), (26, 28), (27, 29), (28, 30), (29, 31), (30, 32)
    };

    public Bitmap RenderPoseOverlay(Bitmap frame, FramePoseResult poseResult, bool drawSkeleton = true, bool drawLandmarks = true)
    {
        if (!_showPose || poseResult.Landmarks.Count == 0)
            return frame;

        var overlay = new Bitmap(frame);
        using var g = Graphics.FromImage(overlay);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.CompositingMode = CompositingMode.SourceOver;

        // 绘制骨骼连线
        if (drawSkeleton)
        {
            foreach (var (from, to) in _skeletonConnections)
            {
                if (from < poseResult.Landmarks.Count && to < poseResult.Landmarks)
                {
                    var fromPoint = poseResult.Landmarks[from];
                    var toPoint = poseResult.Landmarks[to];
                    
                    if (fromPoint.Visibility > 0.5 && toPoint.Visibility > 0.5)
                    {
                        g.DrawLine(_skeletonPen, 
                            fromPoint.Position.X, fromPoint.Position.Y, 
                            toPoint.Position.X, toPoint.Position.Y);
                    }
                }
            }
        }

        // 绘制关键点
        if (drawLandmarks)
        {
            foreach (var landmark in poseResult.Landmarks)
            {
                if (landmark.Visibility > 0.5)
                {
                    g.FillEllipse(_landmarkBrush, 
                        landmark.Position.X - 6, landmark.Position.Y - 6, 12, 12);
                }
            }
        }

        return overlay;
    }

    public Bitmap RenderMetricsOverlay(Bitmap frame, SkiMetrics metrics)
    {
        if (!_showMetrics)
            return frame;

        var overlay = new Bitmap(frame);
        using var g = Graphics.FromImage(overlay);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        // 半透明背景面板
        var panelRect = new Rectangle(20, 20, 220, 180);
        using var backgroundBrush = new SolidBrush(Color.FromArgb(180, 30, 30, 30));
        g.FillRoundedRectangle(backgroundBrush, panelRect, 8);

        // 标题
        using var titleFont = new Font("Segoe UI", 12, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.White);
        g.DrawString("Real-time Metrics", titleFont, titleBrush, new PointF(30, 30));

        // 指标
        using var labelFont = new Font("Segoe UI", 9, FontStyle.Regular);
        using var valueFont = new Font("Segoe UI", 16, FontStyle.Bold);
        using var labelBrush = new SolidBrush(Color.FromArgb(200, 170, 170, 170));

        // 速度
        g.DrawString("Speed", labelFont, labelBrush, new PointF(30, 65));
        using var speedBrush = new SolidBrush(Color.FromArgb(255, 0, 255, 136));
        g.DrawString($"{metrics.SpeedKmh:F1} km/h", valueFont, speedBrush, new PointF(30, 80));

        // 角度
        g.DrawString("Edge Angle", labelFont, labelBrush, new PointF(30, 115));
        using var angleBrush = new SolidBrush(Color.FromArgb(255, 0, 170, 255));
        g.DrawString($"{metrics.EdgeAngle:F1}°", valueFont, angleBrush, new PointF(30, 130));

        // G力
        g.DrawString("G-Force", labelFont, labelBrush, new PointF(30, 165));
        using var gforceBrush = new SolidBrush(Color.FromArgb(255, 255, 170, 0));
        g.DrawString($"{metrics.GForce:F1} G", valueFont, gforceBrush, new PointF(30, 180));

        return overlay;
    }

    public Bitmap RenderComparisonOverlay(Bitmap frame, SkiMetrics currentMetrics, SkiMetrics referenceMetrics)
    {
        if (!_showComparison)
            return frame;

        var overlay = new Bitmap(frame);
        using var g = Graphics.FromImage(overlay);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // 右侧比较面板
        var panelRect = new Rectangle(frame.Width - 240, 20, 220, 220);
        using var backgroundBrush = new SolidBrush(Color.FromArgb(180, 30, 30, 30));
        g.FillRoundedRectangle(backgroundBrush, panelRect, 8);

        // 标题
        using var titleFont = new Font("Segoe UI", 12, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.White);
        g.DrawString("Comparison", titleFont, titleBrush, new PointF(frame.Width - 220, 30));

        using var labelFont = new Font("Segoe UI", 9, FontStyle.Regular);
        using var valueFont = new Font("Segoe UI", 12, FontStyle.Bold);
        using var labelBrush = new SolidBrush(Color.FromArgb(200, 170, 170, 170));
        using var positiveBrush = new SolidBrush(Color.FromArgb(255, 0, 255, 136));
        using var negativeBrush = new SolidBrush(Color.FromArgb(255, 255, 80, 80));

        var yPos = 60;
        var metricsToCompare = new[]
        {
            ("Speed", currentMetrics.SpeedKmh, referenceMetrics.SpeedKmh, "km/h"),
            ("Edge Angle", currentMetrics.EdgeAngle, referenceMetrics.EdgeAngle, "°"),
            ("G-Force", currentMetrics.GForce, referenceMetrics.GForce, "G"),
            ("Posture", currentMetrics.PostureScore, referenceMetrics.PostureScore, "pts")
        };

        foreach (var (name, current, reference, unit) in metricsToCompare)
        {
            g.DrawString(name, labelFont, labelBrush, new PointF(frame.Width - 220, yPos));
            
            var diff = current - reference;
            var diffText = diff >= 0 ? $"+{diff:F1}" : $"{diff:F1}";
            var diffBrush = diff >= 0 ? positiveBrush : negativeBrush;
            
            g.DrawString($"{current:F1} {unit} ({diffText})", valueFont, diffBrush, 
                new PointF(frame.Width - 220, yPos + 15));
            
            yPos += 40;
        }

        return overlay;
    }

    public Bitmap RenderDualVideoOverlay(Bitmap primaryFrame, Bitmap secondaryFrame, FramePoseResult? primaryPose = null, FramePoseResult? secondaryPose = null)
    {
        // 计算目标尺寸：两个视频并排显示
        var targetWidth = (primaryFrame.Width + secondaryFrame.Width) / 2;
        var targetHeight = Math.Max(primaryFrame.Height, secondaryFrame.Height);
        
        var result = new Bitmap(targetWidth * 2, targetHeight);
        using var g = Graphics.FromImage(result);
        g.Clear(Color.Black);

        // 缩放并绘制主视频
        var primaryScale = Math.Min((double)targetWidth / primaryFrame.Width, (double)targetHeight / primaryFrame.Height);
        var primaryDrawWidth = (int)(primaryFrame.Width * primaryScale);
        var primaryDrawHeight = (int)(primaryFrame.Height * primaryScale);
        var primaryX = (targetWidth - primaryDrawWidth) / 2;
        var primaryY = (targetHeight - primaryDrawHeight) / 2;
        g.DrawImage(primaryFrame, primaryX, primaryY, primaryDrawWidth, primaryDrawHeight);

        // 缩放并绘制副视频
        var secondaryScale = Math.Min((double)targetWidth / secondaryFrame.Width, (double)targetHeight / secondaryFrame.Height);
        var secondaryDrawWidth = (int)(secondaryFrame.Width * secondaryScale);
        var secondaryDrawHeight = (int)(secondaryFrame.Height * secondaryScale);
        var secondaryX = targetWidth + (targetWidth - secondaryDrawWidth) / 2;
        var secondaryY = (targetHeight - secondaryDrawHeight) / 2;
        g.DrawImage(secondaryFrame, secondaryX, secondaryY, secondaryDrawWidth, secondaryDrawHeight);

        // 绘制分隔线
        using var separatorPen = new Pen(Color.FromArgb(100, 255, 255, 255), 2);
        g.DrawLine(separatorPen, targetWidth, 0, targetWidth, targetHeight);

        // 绘制标签
        using var labelFont = new Font("Segoe UI", 14, FontStyle.Bold);
        using var labelBrush = new SolidBrush(Color.White);
        using var labelBackground = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
        
        g.FillRectangle(labelBackground, 10, 10, 120, 30);
        g.DrawString("Primary", labelFont, labelBrush, 20, 12);
        
        g.FillRectangle(labelBackground, targetWidth + 10, 10, 120, 30);
        g.DrawString("Secondary", labelFont, labelBrush, targetWidth + 20, 12);

        return result;
    }

    public void SetRenderOptions(bool showPose, bool showMetrics, bool showComparison)
    {
        _showPose = showPose;
        _showMetrics = showMetrics;
        _showComparison = showComparison;
    }
}

/// <summary>
/// Graphics扩展方法
/// </summary>
public static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics g, Brush brush, Rectangle rect, int radius)
    {
        using var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
        path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
        path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
        path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
        path.CloseAllFigures();
        g.FillPath(brush, path);
    }
}
