namespace MarsTown.Sound;

/// <summary>The audio device behind a port (015 FR-003): the game's adapter plays the bank's sound; tests use fakes.</summary>
public interface IAudioPort
{
    /// <summary>Plays the sound of <paramref name="kind"/> at <paramref name="volume"/>, 0 to 1.</summary>
    void Play(SoundKind kind, float volume);
}

/// <summary>
/// Sends the decided sounds to the audio port at the settings' volume (015 US3, US4, FR-010). The port is opened on the
/// first sound that must play, so a muted game never touches the device. If opening or playing throws, the player stops
/// for good and says so once.
/// </summary>
public sealed class SoundPlayer(Func<IAudioPort> open)
{
    /// <summary>The one note when there is no working audio device.</summary>
    public const string UnavailableNote = "Sound is unavailable.";

    private readonly Func<IAudioPort> open = open ?? throw new ArgumentNullException(nameof(open));

    /// <summary>False once the device failed; nothing plays after that.</summary>
    public bool Available { get; private set; } = true;

    /// <summary>Plays <paramref name="kinds"/> unless muted; returns the note the first time the device fails, else null.</summary>
    public string? Play(IReadOnlyList<SoundKind> kinds, SoundSettings settings)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(settings);
        if (!Available || kinds.Count == 0 || settings.Volume <= 0)
        {
            return null;
        }

        try
        {
            port ??= open();
            foreach (var kind in kinds)
            {
                port.Play(kind, settings.Volume);
            }

            return null;
        }
#pragma warning disable CA1031 // Any device failure, of any type, must leave the game running (FR-010).
        catch (Exception)
#pragma warning restore CA1031
        {
            Available = false;
            return UnavailableNote;
        }
    }

    private IAudioPort? port;
}
