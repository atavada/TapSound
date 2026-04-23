using Microsoft.Extensions.DependencyInjection;
using TapSound.Core.Contracts;
using TapSound.Infrastructure.Audio;
using TapSound.Infrastructure.Configuration;
using TapSound.Infrastructure.Input;

namespace TapSound.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTapSoundInfrastructure(
        this IServiceCollection services,
        string? configFilePath = null)
    {
        var resolvedConfigPath = configFilePath ??
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TapSound",
                "config.json");

        services.AddSingleton(new JsonConfigurationOptions(resolvedConfigPath));
        services.AddSingleton<IConfigurationService, JsonConfigurationService>();

        services.AddSingleton<IAudioCache, AudioCache>();
        services.AddSingleton<IAudioPlayer, WasapiAudioPlayer>();

        services.AddSingleton<IGlobalHotkeyService, GlobalHotkeyService>();

        return services;
    }
}
