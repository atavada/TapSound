using System.Text.Json;
using System.Text.Json.Serialization;
using TapSound.Core.Contracts;
using TapSound.Core.Domain;

namespace TapSound.Infrastructure.Configuration;

public sealed class JsonConfigurationService : IConfigurationService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    private readonly JsonConfigurationOptions _options;
    private readonly SemaphoreSlim _ioLock = new(1, 1);

    public JsonConfigurationService(JsonConfigurationOptions options)
    {
        _options = options;
    }

    public async ValueTask<AppConfiguration> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _ioLock.WaitAsync(cancellationToken);
        try
        {
            EnsureConfigDirectory();

            if (!File.Exists(_options.ConfigFilePath))
            {
                var defaultConfig = new AppConfiguration();
                await SaveInternalAsync(defaultConfig, cancellationToken);
                return defaultConfig;
            }

            await using var stream = File.OpenRead(_options.ConfigFilePath);
            var configuration = await JsonSerializer.DeserializeAsync<AppConfiguration>(stream, SerializerOptions, cancellationToken);
            return configuration ?? new AppConfiguration();
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async ValueTask SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken = default)
    {
        await _ioLock.WaitAsync(cancellationToken);
        try
        {
            EnsureConfigDirectory();
            await SaveInternalAsync(configuration, cancellationToken);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private async ValueTask SaveInternalAsync(AppConfiguration configuration, CancellationToken cancellationToken)
    {
        var tempFilePath = _options.ConfigFilePath + ".tmp";

        await using (var stream = File.Create(tempFilePath))
        {
            await JsonSerializer.SerializeAsync(stream, configuration, SerializerOptions, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }

        if (File.Exists(_options.ConfigFilePath))
        {
            File.Delete(_options.ConfigFilePath);
        }

        File.Move(tempFilePath, _options.ConfigFilePath);
    }

    private void EnsureConfigDirectory()
    {
        var directory = Path.GetDirectoryName(_options.ConfigFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
