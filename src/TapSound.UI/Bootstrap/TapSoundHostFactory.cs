using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TapSound.Application.DependencyInjection;
using TapSound.Infrastructure.DependencyInjection;

namespace TapSound.UI.Bootstrap;

public static class TapSoundHostFactory
{
    public static IHost Build(string[]? args = null, string? configFilePath = null)
    {
        var builder = Host.CreateApplicationBuilder(args ?? Array.Empty<string>());

        builder.Services.AddTapSoundApplication();
        builder.Services.AddTapSoundInfrastructure(configFilePath);

        return builder.Build();
    }
}
