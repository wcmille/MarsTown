namespace MarsTown.Sound.Tests;

/// <summary>Records every play request; never touches a device (015 US4 sc.2).</summary>
public sealed class RecordingAudioPort : IAudioPort
{
    public List<(SoundKind Kind, float Volume)> Played { get; } = [];

    public void Play(SoundKind kind, float volume) => Played.Add((kind, volume));
}

/// <summary>A device that fails, on opening or on play.</summary>
public sealed class ThrowingAudioPort : IAudioPort
{
    public int Calls { get; private set; }

    public void Play(SoundKind kind, float volume)
    {
        Calls++;
        throw new InvalidOperationException("no audio device");
    }
}
