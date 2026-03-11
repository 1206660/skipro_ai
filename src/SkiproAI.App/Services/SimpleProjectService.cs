using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 简化版项目服务，移除复杂依赖，快速实现核心功能
/// </summary>
public class SimpleProjectService : IProjectService
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public ProjectSession CreateProject(string name, string description, string primaryVideoPath, string? secondaryVideoPath = null)
    {
        return new ProjectSession
        {
            ProjectName = name,
            Description = description,
            CreatedAt = DateTime.Now,
            LastModifiedAt = DateTime.Now,
            PrimaryVideoPath = primaryVideoPath,
            SecondaryVideoPath = secondaryVideoPath ?? string.Empty,
            SyncOffsetMs = 0
        };
    }

    public async Task SaveProjectAsync(ProjectSession project, string filePath)
    {
        project.LastModifiedAt = DateTime.Now;
        var json = JsonSerializer.Serialize(project, _jsonOptions);
        await File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
    }

    public async Task<ProjectSession> LoadProjectAsync(string filePath)
    {
        var json = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
        var project = JsonSerializer.Deserialize<ProjectSession>(json, _jsonOptions) 
                      ?? throw new InvalidOperationException("Failed to load project file");
        return project;
    }

    public async Task ExportReportAsync(ProjectSession project, string outputPath, string format = "pdf")
    {
        // 简化版：只导出HTML报告，不需要iTextSharp
        if (format.Equals("html", StringComparison.OrdinalIgnoreCase))
        {
            await ExportHtmlReportAsync(project, outputPath);
        }
        else
        {
            // 其他格式暂时返回简单文本
            var sb = new StringBuilder();
            sb.AppendLine($"Ski Analysis Report: {project.ProjectName}");
            sb.AppendLine($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Description: {project.Description}");
            sb.AppendLine();
            sb.AppendLine("Statistics:");
            if (project.FrameMetrics.Any())
            {
                var avgSpeed = project.FrameMetrics.Average(m => m.SpeedKmh);
                var maxSpeed = project.FrameMetrics.Max(m => m.SpeedKmh);
                var avgPosture = project.FrameMetrics.Average(m => m.PostureScore);
                sb.AppendLine($"Average Speed: {avgSpeed:F1} km/h");
                sb.AppendLine($"Maximum Speed: {maxSpeed:F1} km/h");
                sb.AppendLine($"Average Posture Score: {avgPosture:F0} / 100");
                sb.AppendLine($"Total Frames: {project.FrameMetrics.Count}");
            }
            await File.WriteAllTextAsync(outputPath, sb.ToString(), Encoding.UTF8);
        }
    }

    public async Task ExportVideoAsync(ProjectSession project, string outputPath, bool includeOverlay = true, CancellationToken cancellationToken = default, IProgress<double> progress = null)
    {
        // 简化版：导出帧序列到目录，不需要FFmpeg导出
        var outputDir = Path.Combine(Path.GetDirectoryName(outputPath)!, "exported_frames");
        Directory.CreateDirectory(outputDir);
        
        for (int i = 0; i < Math.Min(100, project.FrameMetrics.Count); i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            // 简单生成帧
            using var frame = new System.Drawing.Bitmap(1280, 720);
            using var g = System.Drawing.Graphics.FromImage(frame);
            g.Clear(System.Drawing.Color.Black);
            g.DrawString($"Frame {i}", new System.Drawing.Font("Arial", 32), 
                System.Drawing.Brushes.White, new System.Drawing.PointF(500, 300));
            g.DrawString($"Speed: {project.FrameMetrics[i].SpeedKmh:F1} km/h", 
                new System.Drawing.Font("Arial", 24), System.Drawing.Brushes.Green, 
                new System.Drawing.PointF(500, 350));
            
            frame.Save(Path.Combine(outputDir, $"frame_{i:D6}.png"), System.Drawing.Imaging.ImageFormat.Png);
            
            progress?.Report((double)(i + 1) / Math.Min(100, project.FrameMetrics.Count) * 100);
            await Task.Delay(1, cancellationToken);
        }
        
        // 生成说明文件
        var infoFile = Path.Combine(outputDir, "EXPORT_INFO.txt");
        await File.WriteAllTextAsync(infoFile, 
            $"Frames exported to: {outputDir}\n" +
            $"Total frames: {Math.Min(100, project.FrameMetrics.Count)}\n" +
            $"Use FFmpeg to combine into video: ffmpeg -framerate 30 -i frame_%06d.png output.mp4\n", 
            Encoding.UTF8);
    }

    public async Task ExportCsvDataAsync(ProjectSession project, string outputPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Frame,Time,Speed(km/h),EdgeAngle(°),GForce,KneeAngle(°),HipAngle(°),PostureScore");
        
        foreach (var metrics in project.FrameMetrics)
        {
            sb.AppendLine($"{metrics.FrameNumber},{metrics.Timestamp.TotalSeconds:F2}," +
                          $"{metrics.SpeedKmh:F1},{metrics.EdgeAngle:F1},{metrics.GForce:F1}," +
                          $"{metrics.KneeAngle:F1},{metrics.HipAngle:F1},{metrics.PostureScore:F0}");
        }
        
        await File.WriteAllTextAsync(outputPath, sb.ToString(), Encoding.UTF8);
    }

    private async Task ExportHtmlReportAsync(ProjectSession project, string outputPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html><head><meta charset=\"UTF-8\"><title>Analysis Report</title></head>");
        sb.AppendLine("<body style=\"font-family: Arial; max-width: 1000px; margin: 0 auto; padding: 20px;\">");
        sb.AppendLine($"<h1>Ski Analysis Report: {project.ProjectName}</h1>");
        sb.AppendLine($"<p>Generated: {DateTime.Now:yyyy-MM-dd HH:mm}</p>");
        sb.AppendLine($"<p>Description: {project.Description}</p>");
        
        if (project.FrameMetrics.Any())
        {
            var avgSpeed = project.FrameMetrics.Average(m => m.SpeedKmh);
            var maxSpeed = project.FrameMetrics.Max(m => m.SpeedKmh);
            var avgPosture = project.FrameMetrics.Average(m => m.PostureScore);
            
            sb.AppendLine("<h2>Statistics</h2>");
            sb.AppendLine("<ul>");
            sb.AppendLine($"<li>Average Speed: {avgSpeed:F1} km/h</li>");
            sb.AppendLine($"<li>Maximum Speed: {maxSpeed:F1} km/h</li>");
            sb.AppendLine($"<li>Average Posture Score: {avgPosture:F0} / 100</li>");
            sb.AppendLine($"<li>Total Frames: {project.FrameMetrics.Count}</li>");
            sb.AppendLine("</ul>");
            
            // 简单的数据分析
            sb.AppendLine("<h2>Key Insights</h2>");
            sb.AppendLine("<ul>");
            if (avgSpeed > 50) sb.AppendLine("<li>✅ Great speed maintenance throughout the run</li>");
            if (avgPosture > 70) sb.AppendLine("<li>✅ Excellent posture form overall</li>");
            if (avgPosture < 60) sb.AppendLine("<li>⚠️  Need to improve posture consistency</li>");
            sb.AppendLine("</ul>");
        }
        
        sb.AppendLine("</body></html>");
        
        await File.WriteAllTextAsync(outputPath, sb.ToString(), Encoding.UTF8);
    }
}
