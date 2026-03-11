using Microsoft.Extensions.DependencyInjection;

namespace SkiproAI.Core.Abstractions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCoreServices(this IServiceCollection services)
    {
        // Register core services here
        return services;
    }
}
