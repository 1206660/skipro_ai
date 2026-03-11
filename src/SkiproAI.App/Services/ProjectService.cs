using System.Text.Json;
using System.Text;
using iTextSharp.text;
using iTextSharp.text.pdf;
using SkiproAI.App.Models;
using System.Drawing.Imaging;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;

namespace SkiproAI.App.Services;

/// <summary>
/// 项目管理服务实现
/// </summary>
public class ProjectService : IProjectService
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
        if (format.Equals("pdf", StringComparison.OrdinalIgnoreCase))
        {
            await ExportPdfReportAsync(project, outputPath);
        }
        else if (format.Equals("html", StringComparison.OrdinalIgnoreCase))
        {
            await ExportHtmlReportAsync(project, outputPath);
        }
        else
        {
            throw new NotSupportedException($"Export format {format} is not supported");
        }
    }

    public async Task ExportVideoAsync(ProjectSession project, string outputPath, bool includeOverlay = true, CancellationToken cancellationToken = default, IProgress<double> progress = null)
    {
        // 确保FFmpeg已安装
        await FFmpegDownloader.GetLatestVersion(FFmpegVersion.Official);
        
        // 临时目录存储帧
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        
        try
        {
            // 这里简化实现，实际需要调用渲染服务生成带叠加层的帧
            for (int i = 0; i < project.FrameMetrics.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                // 模拟帧生成
                using var frame = new System.Drawing.Bitmap(1920, 1080);
                using var g = System.Drawing.Graphics.FromImage(frame);
                g.Clear(System.Drawing.Color.Black);
                g.DrawString($"Frame {i}", new System.Drawing.Font("Arial", 48), 
                    System.Drawing.Brushes.White, new System.Drawing.PointF(800, 500));
                
                frame.Save(Path.Combine(tempDir, $"frame_{i:D6}.png"), ImageFormat.Png);
                
                progress?.Report((double)(i + 1) / project.FrameMetrics.Count * 100);
                await Task.Delay(1, cancellationToken);
            }
            
            // 使用FFmpeg合成视频
            var conversion = FFmpeg.Conversions.New()
                .AddParameter($"-framerate 30 -i {Path.Combine(tempDir, "frame_%06d.png")}")
                .AddParameter("-c:v libx264 -pix_fmt yuv420p")
                .SetOutput(outputPath);
            
            conversion.OnProgress += (sender, args) =>
            {
                progress?.Report(args.Percent);
            };
            
            await conversion.Start(cancellationToken);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    public async Task ExportCsvDataAsync(ProjectSession project, string outputPath)
    {
        var sb = new StringBuilder();
        
        // 表头
        sb.AppendLine("Frame,Time,Speed(km/h),EdgeAngle(°),GForce,KneeAngle(°),HipAngle(°),ShoulderAngle(°),BalanceScore,PostureScore");
        
        // 数据行
        foreach (var metrics in project.FrameMetrics)
        {
            sb.AppendLine($"{metrics.FrameNumber},{metrics.Timestamp.TotalSeconds:F2}," +
                          $"{metrics.SpeedKmh:F1},{metrics.EdgeAngle:F1},{metrics.GForce:F1}," +
                          $"{metrics.KneeAngle:F1},{metrics.HipAngle:F1},{metrics.ShoulderAngle:F1}," +
                          $"{metrics.BalanceScore:F0},{metrics.PostureScore:F0}");
        }
        
        await File.WriteAllTextAsync(outputPath, sb.ToString(), Encoding.UTF8);
    }

    private async Task ExportPdfReportAsync(ProjectSession project, string outputPath)
    {
        await Task.Run(() =>
        {
            var doc = new Document(PageSize.A4);
            PdfWriter.GetInstance(doc, new FileStream(outputPath, FileMode.Create));
            doc.Open();

            // 标题
            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18);
            doc.Add(new Paragraph($"Ski Analysis Report: {project.ProjectName}", titleFont));
            doc.Add(new Paragraph($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}", FontFactory.GetFont(FontFactory.HELVETICA, 10)));
            doc.Add(new Paragraph($"Description: {project.Description}", FontFactory.GetFont(FontFactory.HELVETICA, 10)));
            doc.Add(Chunk.NEWLINE);

            // 统计信息
            var sectionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
            doc.Add(new Paragraph("Session Statistics", sectionFont));
            doc.Add(Chunk.NEWLINE);

            if (project.FrameMetrics.Any())
            {
                var avgSpeed = project.FrameMetrics.Average(m => m.SpeedKmh);
                var maxSpeed = project.FrameMetrics.Max(m => m.SpeedKmh);
                var avgPosture = project.FrameMetrics.Average(m => m.PostureScore);
                var totalTime = project.FrameMetrics.Last().Timestamp.TotalSeconds;

                var table = new PdfPTable(2);
                table.WidthPercentage = 100;
                table.AddCell("Metric");
                table.AddCell("Value");
                table.AddCell("Total Duration");
                table.AddCell($"{TimeSpan.FromSeconds(totalTime):hh\\:mm\\:ss}");
                table.AddCell("Average Speed");
                table.AddCell($"{avgSpeed:F1} km/h");
                table.AddCell("Maximum Speed");
                table.AddCell($"{maxSpeed:F1} km/h");
                table.AddCell("Average Posture Score");
                table.AddCell($"{avgPosture:F0} / 100");
                table.AddCell("Total Frames");
                table.AddCell($"{project.FrameMetrics.Count}");
                
                doc.Add(table);
            }

            doc.Add(Chunk.NEWLINE);
            doc.Add(new Paragraph("Key Insights", sectionFont));
            doc.Add(Chunk.NEWLINE);

            if (project.FrameMetrics.Any())
            {
                var insights = GenerateInsights(project);
                foreach (var insight in insights)
                {
                    doc.Add(new Paragraph($"• {insight}", FontFactory.GetFont(FontFactory.HELVETICA, 12)));
                    doc.Add(Chunk.NEWLINE);
                }
            }

            doc.Close();
        });
    }

    private async Task ExportHtmlReportAsync(ProjectSession project, string outputPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("    <meta charset=\"UTF-8\">");
        sb.AppendLine($"    <title>Ski Analysis Report: {project.ProjectName}</title>");
        sb.AppendLine("    <style>");
        sb.AppendLine("        body { font-family: Arial, sans-serif; margin: 40px; }");
        sb.AppendLine("        .header { text-align: center; margin-bottom: 40px; }");
        sb.AppendLine("        .section { margin-bottom: 30px; }");
        sb.AppendLine("        table { border-collapse: collapse; width: 100%; }");
        sb.AppendLine("        th, td { border: 1px solid #ddd; padding: 8px; text-align: left; }");
        sb.AppendLine("        th { background-color: #f2f2f2; }");
        sb.AppendLine("    </style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine("    <div class=\"header\">");
        sb.AppendLine($"        <h1>Ski Analysis Report: {project.ProjectName}</h1>");
        sb.AppendLine($"        <p>Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}</p>");
        sb.AppendLine($"        <p>Description: {project.Description}</p>");
        sb.AppendLine("    </div>");

        sb.AppendLine("    <div class=\"section\">");
        sb.AppendLine("        <h2>Session Statistics</h2>");
        sb.AppendLine("        <table>");
        sb.AppendLine("            <tr><th>Metric</th><th>Value</th></tr>");

        if (project.FrameMetrics.Any())
        {
            var avgSpeed = project.FrameMetrics.Average(m => m.SpeedKmh);
            var maxSpeed = project.FrameMetrics.Max(m => m.SpeedKmh);
            var avgPosture = project.FrameMetrics.Average(m => m.PostureScore);
            var totalTime = project.FrameMetrics.Last().Timestamp.TotalSeconds;

            sb.AppendLine($"            <tr><td>Total Duration</td><td>{TimeSpan.FromSeconds(totalTime):hh\\:mm\\:ss}</td></tr>");
            sb.AppendLine($"            <tr><td>Average Speed</td><td>{avgSpeed:F1} km/h</td></tr>");
            sb.AppendLine($"            <tr><td>Maximum Speed</td><td>{maxSpeed:F1} km/h</td></tr>");
            sb.AppendLine($"            <tr><td>Average Posture Score</td><td>{avgPosture:F0} / 100</td></tr>");
            sb.AppendLine($"            <tr><td>Total Frames</td><td>{project.FrameMetrics.Count}</td></tr>");
        }

        sb.AppendLine("        </table>");
        sb.AppendLine("    </div>");

        sb.AppendLine("    <div class=\"section\">");
        sb.AppendLine("        <h2>Key Insights</h2>");
        sb.AppendLine("        <ul>");

        var insights = GenerateInsights(project);
        foreach (var insight in insights)
        {
            sb.AppendLine($"            <li>{insight}</li>");
        }

        sb.AppendLine("        </ul>");
        sb.AppendLine("    </div>");

        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        await File.WriteAllTextAsync(outputPath, sb.ToString(), Encoding.UTF8);
    }

    private List<string> GenerateInsights(ProjectSession project)
    {
        var insights = new List<string>();

        if (!project.FrameMetrics.Any())
            return insights;

        var avgSpeed = project.FrameMetrics.Average(m => m.SpeedKmh);
        var avgPosture = project.FrameMetrics.Average(m => m.PostureScore);
        var highSpeedFrames = project.FrameMetrics.Count(m => m.SpeedKmh > 70);
        var lowPostureFrames = project.FrameMetrics.Count(m => m.PostureScore < 60);

        if (avgSpeed > 60)
        {
            insights.Add($"Excellent average speed of {avgSpeed:F1} km/h, indicating strong momentum throughout the run.");
        }
        else if (avgSpeed < 40)
        {
            insights.Add($"Your average speed was {avgSpeed:F1} km/h. Try to maintain more consistent speed through turns for better performance.");
        }

        if (avgPosture > 80)
        {
            insights.Add($"Outstanding posture score of {avgPosture:F0}/100! Your form was excellent throughout the session.");
        }
        else if (avgPosture < 60)
        {
            insights.Add($"Your average posture score was {avgPosture:F0}/100. Focus on maintaining proper knee bend and upper body position.");
        }

        if (highSpeedFrames > project.FrameMetrics.Count * 0.3)
        {
            insights.Add($"You spent {highSpeedFrames * 100 / project.FrameMetrics.Count:F0}% of your run above 70 km/h - great job maintaining speed!");
        }

        if (lowPostureFrames > project.FrameMetrics.Count * 0.2)
        {
            insights.Add($"You had poor posture in {lowPostureFrames * 100 / project.FrameMetrics.Count:F0}% of frames. Consider drills to improve form consistency.");
        }

        return insights;
    }
}
