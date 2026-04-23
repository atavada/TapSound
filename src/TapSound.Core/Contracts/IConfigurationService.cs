using TapSound.Core.Domain;

namespace TapSound.Core.Contracts;

public interface IConfigurationService
{
    ValueTask<AppConfiguration> LoadAsync(CancellationToken cancellationToken = default);
    ValueTask SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken = default);
}
