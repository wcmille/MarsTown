using MarsTown.Scene;
using MarsTown.Sound;

namespace MarsTown.Game;

/// <summary>
/// The window's sound (015): after each colony read it asks the decider which sounds are new and plays them through
/// the player at the settings' volume; it keeps the control's state on the session and takes key M, a click on the
/// control and the wheel over it. A new session (a project opened or switched) starts silent. It holds the window's
/// sound logic so that the untestable window class only calls it (lesson 2026-12-21, window logic out of the Game class).
/// </summary>
public sealed class GameSound
{
    private readonly SoundSettingsFile file;
    private readonly SoundDecider decider = new();
    private readonly SoundPlayer player;

    public GameSound(SoundSettingsFile file, Func<IAudioPort> open)
    {
        ArgumentNullException.ThrowIfNull(file);
        this.file = file;
        player = new SoundPlayer(open);
        Settings = file.Read();
    }

    /// <summary>The sound of this machine: the settings in %LOCALAPPDATA%\MarsTown (D7) and MonoGame's device (D2).</summary>
    public static GameSound ForMachine() =>
        new(new SoundSettingsFile(Projects.Settings.SettingsStore.DefaultFolder()), () => new MonoGameAudio(SoundBank.Create(SoundTable.Default)));

    public SoundSettings Settings { get; private set; }

    /// <summary>Decides and plays once per colony read of <paramref name="session"/>, at game time <paramref name="now"/>.</summary>
    public void Update(MapSession session, TimeSpan now)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session, current))
        {
            decider.Reset();
            (current, reads) = (session, -1);
        }

        Show(session);
        if (session.Reads == reads)
        {
            return;
        }

        reads = session.Reads;
        // Only the event ids and kinds and the colony's counts reach the decider, never agent-written text (015 edge cases).
        var kinds = decider.Decide(new SoundFrame(SoundEvents.From(session.LastHistory), SoundFacts.From(session.View)), now);
        if (player.Play(kinds, Settings) is { } note)
        {
            session.AddNote(note);
        }
    }

    private MapSession? current;
    private int reads = -1;

    /// <summary>Key M: sound on or off. False while the project dialog or the beacon panel is open.</summary>
    public bool Key(MapSession session) => Takes(session) && Change(session, Settings.Toggled());

    /// <summary>A left click: true when it was on the control, which toggles the sound.</summary>
    public bool Click(Point2 at, MapSession session) => Over(at, session) && Change(session, Settings.Toggled());

    /// <summary>Wheel steps: true when the mouse is over the control, which changes the volume by 10 percent a step.</summary>
    public bool Wheel(int steps, Point2 at, MapSession session) => Over(at, session) && Change(session, Settings.Stepped(steps));

    private static bool Takes(MapSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return !session.MenuOpen && !session.DeskOpen;
    }

    private static bool Over(Point2 at, MapSession session) => Takes(session) && SoundControl.Box(session.Size).Contains(at);

    /// <summary>Applies and keeps <paramref name="settings"/> (a failed write still applies for this run); true.</summary>
    private bool Change(MapSession session, SoundSettings settings)
    {
        Settings = settings;
        file.Write(settings);
        Show(session);
        return true;
    }

    private void Show(MapSession session) => session.Sound = new SoundControlState(Settings.Muted, Settings.VolumePercent);
}
