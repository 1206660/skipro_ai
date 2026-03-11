using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SkiproAI.ChildProcess.Ipc;
using SkiproAI.Core.Abstractions;

namespace SkiproAI.ChildProcess;

class Program
{
    static async Task Main(string[] args)
    {
        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);
        
        var serviceProvider = serviceCollection.BuildServiceProvider();
        
        var processHost = serviceProvider.GetRequiredService<ProcessHost>();
        await processHost.RunAsync(args);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddCoreServices();
        services.AddSingleton<ProcessHost>();
        services.AddSingleton<IIpcServer, NamedPipeIpcServer>();
    }
}
