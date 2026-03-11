using System;
using System.Threading;
using System.Threading.Tasks;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// 项目管理服务接口
/// </summary>
public interface IProjectService
{
    /// <summary>
    /// 创建新项目
    /// </summary>
    ProjectSession CreateProject(string name, string description, string primaryVideoPath, string? secondaryVideoPath = null);
    
    /// <summary>
    /// 保存项目到文件
    /// </summary>
    Task SaveProjectAsync(ProjectSession project, string filePath);
    
    /// <summary>
    /// 从文件加载项目
    /// </summary>
    Task<ProjectSession> LoadProjectAsync(string filePath);
    
    /// <summary>
    /// 导出分析报告
    /// </summary>
    Task ExportReportAsync(ProjectSession project, string outputPath, string format = "pdf");
    
    /// <summary>
    /// 导出带叠加层的视频
    /// </summary>
    Task ExportVideoAsync(ProjectSession project, string outputPath, bool includeOverlay = true, CancellationToken cancellationToken = default, IProgress<double> progress = null);
    
    /// <summary>
    /// 导出CSV数据
    /// </summary>
    Task ExportCsvDataAsync(ProjectSession project, string outputPath);
}
