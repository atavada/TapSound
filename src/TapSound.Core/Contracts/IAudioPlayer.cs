using TapSound.Core.Domain;

namespace TapSound.Core.Contracts;

public interface IAudioPlayer : IDisposable
{
    ValueTask StartAsync(CancellationToken cancellationToken = default);
    ValueTask PlayAsync(CachedAudio audio, float volume, CancellationToken cancellationToken = default);
    ValueTask StopAsync(CancellationToken cancellationToken = default);
}
