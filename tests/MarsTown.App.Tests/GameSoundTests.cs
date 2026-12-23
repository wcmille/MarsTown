using System.Text.Json.Nodes;
using MarsTown.Scene;
using MarsTown.Scene.Menu;
using MarsTown.Sound;

namespace MarsTown.Game.Tests;

/// <summary>
/// 015 T015 (US1 to US4, FR-008 to FR-011, D4 to D7): the window's sound wiring through <see cref="GameSound"/>, with a
/// fake audio port, a temporary settings folder and injected game times. No device, no real clock, no sleeps.
/// </summary>
public sealed class GameSoundTests : IDisposable
{
    private static readonly string Colony = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"));

    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-gamesound-" + Guid.NewGuid().ToString("N"));
    private readonly RecordingPort port = new();
    private int opened;
    private int events = 50;
    private TimeSpan now;

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private sealed class RecordingPort : IAudioPort
    {
        public List<(SoundKind Kind, float Volume)> Played { get; } = [];

        public void Play(SoundKind kind, float volume) => Played.Add((kind, volume));
    }

    private sealed class ThrowingPort : IAudioPort
    {
        public void Play(SoundKind kind, float volume) => throw new InvalidOperationException("no audio device");
    }

    private static string History(int count) =>
        new JsonArray([.. Enumerable.Range(1, count).Select(i => (JsonNode)new JsonObject { ["event_id"] = i, ["kind"] = "started", ["agent"] = "Hodor", ["message"] = "bug_found", ["recorded_at"] = "2026-12-21T10:00:00Z" })]).ToJsonString();

    private MapSession NewSession() => new(() => new ColonySnapshot(Colony, History(events)));

    private GameSound NewSound(SoundSettings? settings = null, Func<IAudioPort>? open = null)
    {
        if (settings is not null)
        {
            new SoundSettingsFile(folder).Write(settings);
        }

        return new GameSound(new SoundSettingsFile(folder), open ?? (() =>
        {
            opened++;
            return port;
        }));
    }

    /// <summary>One read of the session and one sound update, two seconds after the last.</summary>
    private void Frame(MapSession session, GameSound sound)
    {
        session.Update(now, focused: false);
        sound.Update(session, now);
        now += MapSession.RefreshEvery;
    }

    private static Point2 Center(MapSession session)
    {
        var box = SoundControl.Box(session.Size);
        return new Point2(box.Left + (box.Width / 2), box.Top + (box.Height / 2));
    }

    private static int CountText(Scene.Scene scene, string text) => scene.Primitives.OfType<TextPrimitive>().Count(t => t.Text.Contains(text, StringComparison.Ordinal));

    [Fact]
    public void Opening_is_silent_then_a_new_event_sounds_once()
    {
        // US2 sc.1 and 2, US1 sc.4.
        var session = NewSession();
        var sound = NewSound(new SoundSettings(false, 50));
        Frame(session, sound);
        Assert.Empty(port.Played);
        events = 51;
        Frame(session, sound);
        Assert.Equal([(SoundKind.AgentStarts, 0.5f)], port.Played);
        sound.Update(session, now);
        Frame(session, sound);
        Assert.Single(port.Played);
    }

    [Fact]
    public void Muted_by_default_plays_nothing_opens_no_device_and_unmuting_does_not_replay()
    {
        // D4, US3 sc.1, SC-005.
        var session = NewSession();
        var sound = NewSound();
        Frame(session, sound);
        events = 52;
        Frame(session, sound);
        Assert.Empty(port.Played);
        Assert.Equal(0, opened);
        Assert.True(sound.Key(session));
        Frame(session, sound);
        Assert.Empty(port.Played);
        events = 53;
        Frame(session, sound);
        Assert.Single(port.Played);
    }

    [Fact]
    public void Key_m_toggles_and_the_file_keeps_it()
    {
        // US3 sc.3, D7: the state survives a restart.
        var session = NewSession();
        var sound = NewSound();
        Assert.True(sound.Key(session));
        Assert.Equal(new SoundSettings(false, 50), sound.Settings);
        Frame(session, sound);
        Assert.Equal(new SoundSettings(false, 50), new SoundSettingsFile(folder).Read());
        Assert.Equal(new SoundSettings(false, 50), NewSound().Settings);
        sound.Key(session);
        sound.Flush();
        Assert.Equal(new SoundSettings(true, 50), new SoundSettingsFile(folder).Read());
    }

    [Fact]
    public void A_click_on_the_control_toggles_and_a_click_elsewhere_is_not_taken()
    {
        var session = NewSession();
        var sound = NewSound();
        Frame(session, sound);
        Assert.False(sound.Click(new Point2(100, 100), session));
        Assert.True(sound.Settings.Muted);
        Assert.True(sound.Click(Center(session), session));
        Assert.False(sound.Settings.Muted);
    }

    [Fact]
    public void The_wheel_over_the_control_steps_the_volume_and_is_taken()
    {
        var session = NewSession();
        var sound = NewSound();
        Frame(session, sound);
        Assert.True(sound.Wheel(1, Center(session), session));
        Assert.Equal(60, sound.Settings.VolumePercent);
        Assert.True(sound.Wheel(-3, Center(session), session));
        Assert.Equal(30, sound.Settings.VolumePercent);
        Assert.False(sound.Wheel(1, new Point2(100, 100), session));
        Frame(session, sound);
        Assert.Equal(new SoundSettings(true, 30), new SoundSettingsFile(folder).Read());
    }

    [Fact]
    public void Nothing_is_taken_while_the_project_dialog_or_the_beacon_panel_is_open()
    {
        var session = NewSession();
        var sound = NewSound();
        Frame(session, sound);
        session.Menu = new MenuState(MenuMode.List, [], -1, 0, @"C:\GitProjects\MarsTown", @"C:\GitProjects", null, [], false, false);
        Assert.False(sound.Click(Center(session), session));
        Assert.False(sound.Wheel(1, Center(session), session));
        Assert.False(sound.Key(session));
        session.Menu = MenuState.Closed(@"C:\GitProjects");
        session.DeskOpen = true;
        Assert.False(sound.Click(Center(session), session));
        Assert.False(sound.Key(session));
        Assert.Equal(SoundSettings.Default, sound.Settings);
    }

    [Fact]
    public void A_new_session_is_silent_for_its_history()
    {
        // 016's project switch: the new project's history is not new.
        var sound = NewSound(new SoundSettings(false, 50));
        var first = NewSession();
        Frame(first, sound);
        events = 80;
        var second = NewSession();
        Frame(second, sound);
        Assert.Empty(port.Played);
        events = 81;
        Frame(second, sound);
        Assert.Single(port.Played);
    }

    [Fact]
    public void A_device_that_fails_adds_one_ticker_note_and_the_game_goes_on()
    {
        // US4 sc.1, SC-006.
        var session = NewSession();
        var sound = NewSound(new SoundSettings(false, 50), () => new ThrowingPort());
        Frame(session, sound);
        for (var i = 0; i < 3; i++)
        {
            events++;
            Frame(session, sound);
        }

        Assert.Equal(1, CountText(session.Scene, SoundPlayer.UnavailableNote));
    }

    [Fact]
    public void The_control_shows_the_state_on_the_session_and_its_hover()
    {
        var session = NewSession();
        var sound = NewSound();
        Frame(session, sound);
        Assert.Equal(new SoundControlState(true, 50), session.Sound);
        Assert.Equal(1, CountText(session.Scene, SoundControl.OffText));
        sound.Key(session);
        Assert.Equal(new SoundControlState(false, 50), session.Sound);
        Assert.Equal(1, CountText(session.Scene, SoundControl.OnText));
        Assert.Contains(session.SceneAt(Center(session)).Primitives, p => p.Part == "sound_hover");
        Assert.DoesNotContain(session.SceneAt(new Point2(100, 100)).Primitives, p => p.Part == "sound_hover");
    }
}
