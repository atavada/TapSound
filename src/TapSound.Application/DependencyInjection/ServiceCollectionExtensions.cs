using Microsoft.Extensions.DependencyInjection;
using TapSound.Application.Services;

namespace TapSound.Application.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTapSoundApplication(this IServiceCollection services)
    {
        services.AddSingleton<AudioOrchestrator>();
        return services;
    }
}
