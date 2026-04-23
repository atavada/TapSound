using System.Collections.Concurrent;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using TapSound.Core.Contracts;
using TapSound.Core.Domain;

namespace TapSound.Infrastructure.Audio;

public sealed class AudioCache : IAudioCache
{
    public const int TargetSampleRate = 48000;
    public const int TargetChannels = 2;

    private readonly ConcurrentDictionary<string, CachedAudio> _cache = new();

    public ValueTask PreloadAsync(SoundDefinition sound, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _cache.GetOrAdd(sound.Id, _ => DecodeToTargetFormat(sound));
        return ValueTask.CompletedTask;
    }

    public async ValueTask PreloadManyAsync(IEnumerable<SoundDefinition> sounds, CancellationToken cancellationToken = default)
    {
        foreach (var sound in sounds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await PreloadAsync(sound, cancellationToken);
        }
    }

    public bool TryGet(string soundId, out CachedAudio cachedAudio)
    {
        return _cache.TryGetValue(soundId, out cachedAudio!);
    }

    public void Clear()
    {
        _cache.Clear();
    }

    private static CachedAudio DecodeToTargetFormat(SoundDefinition sound)
    {
        using var reader = new AudioFileReader(sound.FilePath);

        ISampleProvider sampleProvider = reader;

        if (sampleProvider.WaveFormat.Channels == 1)
        {
            sampleProvider = new MonoToStereoSampleProvider(sampleProvider);
        }
        else if (sampleProvider.WaveFormat.Channels > 2)
        {
            var multiplexingProvider = new MultiplexingSampleProvider(new[] { sampleProvider }, 2);
            multiplexingProvider.ConnectInputToOutput(0, 0);
            multiplexingProvider.ConnectInputToOutput(1, 1);
            sampleProvider = multiplexingProvider;
        }

        if (sampleProvider.WaveFormat.SampleRate != TargetSampleRate)
        {
            sampleProvider = new WdlResamplingSampleProvider(sampleProvider, TargetSampleRate);
        }

        var samples = ReadAllSamples(sampleProvider);

        return new CachedAudio
        {
            SoundId = sound.Id,
            SampleRate = TargetSampleRate,
            Channels = TargetChannels,
            Samples = samples
        };
    }

    private static float[] ReadAllSamples(ISampleProvider provider)
    {
        const int frameChunk = 4096;
        var chunkSize = frameChunk * provider.WaveFormat.Channels;
        var buffer = new float[chunkSize];
        var samples = new List<float>(chunkSize * 4);

        int read;
        while ((read = provider.Read(buffer, 0, buffer.Length)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                samples.Add(buffer[i]);
            }
        }

        return samples.ToArray();
    }
}
