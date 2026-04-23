using TapSound.Core.Contracts;
using TapSound.Core.Domain;

namespace TapSound.Application.Services;

public sealed class AudioOrchestrator : IAsyncDisposable
{
    private readonly IConfigurationService _configurationService;
    private readonly IAudioCache _audioCache;
    private readonly IAudioPlayer _audioPlayer;
    private readonly IGlobalHotkeyService _globalHotkeyService;
    private readonly SemaphoreSlim _stateLock = new(1, 1);

    private AppConfiguration? _configuration;
    private Dictionary<KeyChord, string> _bindingByChord = new();
    private bool _started;

    public AudioOrchestrator(
        IConfigurationService configurationService,
        IAudioCache audioCache,
        IAudioPlayer audioPlayer,
        IGlobalHotkeyService globalHotkeyService)
    {
        _configurationService = configurationService;
        _audioCache = audioCache;
        _audioPlayer = audioPlayer;
        _globalHotkeyService = globalHotkeyService;
    }

    public async ValueTask StartAsync(CancellationToken cancellationToken = default)
    {
        await _stateLock.WaitAsync(cancellationToken);
        try
        {
            if (_started)
            {
                return;
            }

            _configuration = await _configurationService.LoadAsync(cancellationToken);

            _bindingByChord = _configuration.Bindings
                .GroupBy(binding => binding.Chord)
                .ToDictionary(group => group.Key, group => group.First().SoundId);

            await _audioCache.PreloadManyAsync(
                _configuration.Sounds.Where(sound => sound.Preload),
                cancellationToken);

            await _audioPlayer.StartAsync(cancellationToken);

            _globalHotkeyService.HotkeyPressed += OnHotkeyPressed;
            await _globalHotkeyService.StartAsync(cancellationToken);
            _started = true;
        }
        finally
        {
            _stateLock.Release();
        }
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken = default)
    {
        await _stateLock.WaitAsync(cancellationToken);
        try
        {
            if (!_started)
            {
                return;
            }

            _globalHotkeyService.HotkeyPressed -= OnHotkeyPressed;
            await _globalHotkeyService.StopAsync(cancellationToken);
            await _audioPlayer.StopAsync(cancellationToken);
            _started = false;
        }
        finally
        {
            _stateLock.Release();
        }
    }

    public async ValueTask<AppConfiguration?> GetCurrentConfigurationAsync(CancellationToken cancellationToken = default)
    {
        await _stateLock.WaitAsync(cancellationToken);
        try
        {
            return _configuration;
        }
        finally
        {
            _stateLock.Release();
        }
    }

    private void OnHotkeyPressed(object? sender, KeyChord keyChord)
    {
        _ = HandleHotkeyAsync(keyChord);
    }

    private async Task HandleHotkeyAsync(KeyChord keyChord)
    {
        var configuration = _configuration;
        if (configuration is null)
        {
            return;
        }

        if (!_bindingByChord.TryGetValue(keyChord, out var soundId))
        {
            return;
        }

        var sound = configuration.Sounds.FirstOrDefault(item => item.Id == soundId);
        if (sound is null)
        {
            return;
        }

        if (!_audioCache.TryGet(sound.Id, out var cachedAudio))
        {
            return;
        }

        var playbackVolume = Math.Clamp(sound.Volume * configuration.MasterVolume, 0f, 1f);

        try
        {
            await _audioPlayer.PlayAsync(cachedAudio, playbackVolume);
        }
        catch
        {
            // Keep the event pipeline resilient. Logging can be added in the next phase.
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _audioPlayer.Dispose();
        _globalHotkeyService.Dispose();
        _stateLock.Dispose();
    }
}
