using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SkiproAI.App.Services;

namespace SkiproAI.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public IServiceProvider ServiceProvider { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);
        ServiceProvider = serviceCollection.BuildServiceProvider();

        var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // 注册服务
        services.AddSingleton<IVideoDecoderService, VideoDecoderService>();
        services.AddSingleton<IPoseEstimationService, MediaPipePoseEstimationService>();
        services.AddSingleton<IOverlayRendererService, OverlayRendererService>();
        services.AddSingleton<IProjectService, ProjectService>();
        
        // 注册ViewModel
        services.AddSingleton<MainWindowViewModel>();
        
        // 注册主窗口
        services.AddTransient<MainWindow>();
    }
}
