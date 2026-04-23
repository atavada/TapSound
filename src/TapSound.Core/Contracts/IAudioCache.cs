using TapSound.Core.Domain;

namespace TapSound.Core.Contracts;

public interface IAudioCache
{
    ValueTask PreloadAsync(SoundDefinition sound, CancellationToken cancellationToken = default);
    ValueTask PreloadManyAsync(IEnumerable<SoundDefinition> sounds, CancellationToken cancellationToken = default);
    bool TryGet(string soundId, out CachedAudio cachedAudio);
    void Clear();
}
