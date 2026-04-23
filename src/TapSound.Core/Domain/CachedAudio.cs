namespace TapSound.Core.Domain;

public sealed class CachedAudio
{
    public required string SoundId { get; init; }
    public required int SampleRate { get; init; }
    public required int Channels { get; init; }
    public required float[] Samples { get; init; }
}
