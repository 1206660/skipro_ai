using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SkiproAI.Core.Abstractions;
using SkiproAI.Infrastructure.Configuration;

namespace SkiproAI.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);
        
        ServiceProvider = serviceCollection.BuildServiceProvider();
        
        base.OnStartup(e);
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Register core services
        services.AddCoreServices();
        
        // Register infrastructure services
        services.AddInfrastructureServices();
        
        // Register ViewModels
        services.AddTransient<MainWindowViewModel>();
        
        // Register Windows
        services.AddTransient<MainWindow>();
    }
}
