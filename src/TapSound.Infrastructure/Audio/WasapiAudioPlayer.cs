using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using TapSound.Core.Contracts;
using TapSound.Core.Domain;

namespace TapSound.Infrastructure.Audio;

public sealed class WasapiAudioPlayer : IAudioPlayer
{
    private readonly object _sync = new();
    private readonly WaveFormat _mixFormat = WaveFormat.CreateIeeeFloatWaveFormat(AudioCache.TargetSampleRate, AudioCache.TargetChannels);

    private MixingSampleProvider _mixer;
    private WasapiOut? _output;
    private bool _started;

    public WasapiAudioPlayer()
    {
        _mixer = new MixingSampleProvider(_mixFormat)
        {
            ReadFully = true
        };
    }

    public ValueTask StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("WasapiAudioPlayer hanya didukung di Windows.");
        }

        lock (_sync)
        {
            if (_started)
            {
                return ValueTask.CompletedTask;
            }

            var deviceEnumerator = new MMDeviceEnumerator();
            var defaultOutputDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            _output = new WasapiOut(defaultOutputDevice, AudioClientShareMode.Shared, useEventSync: true, latency: 20);
            _output.Init(_mixer.ToWaveProvider());
            _output.Play();

            _started = true;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask PlayAsync(CachedAudio audio, float volume, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            if (!_started || _output is null)
            {
                throw new InvalidOperationException("Audio player belum dijalankan.");
            }

            var sampleProvider = new CachedAudioSampleProvider(audio, _mixFormat);
            var volumeProvider = new VolumeSampleProvider(sampleProvider)
            {
                Volume = Math.Clamp(volume, 0f, 1f)
            };

            _mixer.AddMixerInput(volumeProvider);
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            if (!_started)
            {
                return ValueTask.CompletedTask;
            }

            _output?.Stop();
            _output?.Dispose();
            _output = null;

            _mixer = new MixingSampleProvider(_mixFormat)
            {
                ReadFully = true
            };

            _started = false;
        }

        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _output?.Dispose();
            _output = null;
            _started = false;
        }
    }

    private sealed class CachedAudioSampleProvider : ISampleProvider
    {
        private readonly CachedAudio _audio;
        private readonly WaveFormat _waveFormat;
        private int _position;

        public CachedAudioSampleProvider(CachedAudio audio, WaveFormat outputWaveFormat)
        {
            _audio = audio;
            _waveFormat = outputWaveFormat;
        }

        public WaveFormat WaveFormat => _waveFormat;

        public int Read(float[] buffer, int offset, int count)
        {
            var remaining = _audio.Samples.Length - _position;
            if (remaining <= 0)
            {
                return 0;
            }

            var toCopy = Math.Min(remaining, count);
            Array.Copy(_audio.Samples, _position, buffer, offset, toCopy);
            _position += toCopy;
            return toCopy;
        }
    }
}
