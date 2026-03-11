using Microsoft.Extensions.DependencyInjection;

namespace SkiproAI.Infrastructure.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        // Register infrastructure services here
        return services;
    }
}
