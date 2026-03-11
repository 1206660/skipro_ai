using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SkiproAI.App.Services;

namespace SkiproAI.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public static new App Current => (App)Application.Current;

    protected override void OnStartup(StartupEventArgs e)
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        var serviceProvider = services.BuildServiceProvider();

        var mainWindow = serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // 注册服务（极简版，保证可编译运行）
        services.AddSingleton<IVideoPlaybackService, SimpleVideoPlaybackService>();
        services.AddSingleton<IPoseEstimationService, SimplePoseEstimationService>();
        services.AddSingleton<IProjectService, SimpleProjectService>();
        
        // 注册主窗口
        services.AddTransient<MainWindow>();
    }
}
