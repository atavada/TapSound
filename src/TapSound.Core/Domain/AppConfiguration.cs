namespace TapSound.Core.Domain;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8
}

public readonly record struct KeyChord(int VirtualKey, KeyModifiers Modifiers);

public sealed class SoundDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string FilePath { get; init; }
    public float Volume { get; init; } = 1.0f;
    public bool Preload { get; init; } = true;
}

public sealed class KeyBinding
{
    public required string Id { get; init; }
    public required string SoundId { get; init; }
    public required KeyChord Chord { get; init; }
}

public sealed class AppConfiguration
{
    public int Version { get; init; } = 1;
    public float MasterVolume { get; init; } = 1.0f;
    public List<SoundDefinition> Sounds { get; init; } = new();
    public List<KeyBinding> Bindings { get; init; } = new();
}
