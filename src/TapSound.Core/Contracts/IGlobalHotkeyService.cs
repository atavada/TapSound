using TapSound.Core.Domain;

namespace TapSound.Core.Contracts;

public interface IGlobalHotkeyService : IDisposable
{
    event EventHandler<KeyChord>? HotkeyPressed;

    ValueTask StartAsync(CancellationToken cancellationToken = default);
    ValueTask StopAsync(CancellationToken cancellationToken = default);
}
