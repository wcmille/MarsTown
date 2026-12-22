namespace MarsTown.Sound.Tests;

/// <summary>015 US3, US4, FR-010, SC-005, SC-006: the player with a recording and a throwing port.</summary>
public sealed class SoundPlayerTests
{
    private static readonly SoundSettings On = new(false, 50);

    [Fact]
    public void Plays_each_kind_at_the_volume()
    {
        // US3 sc.2: 40 percent is 0.4.
        var port = new RecordingAudioPort();
        var player = new SoundPlayer(() => port);
        Assert.Null(player.Play([SoundKind.AgentStarts, SoundKind.TestRed], new SoundSettings(false, 40)));
        Assert.Equal([(SoundKind.AgentStarts, 0.4f), (SoundKind.TestRed, 0.4f)], port.Played);
    }

    [Fact]
    public void Muted_or_silent_plays_nothing_and_opens_no_port()
    {
        // US3 sc.1, SC-005.
        var opened = 0;
        var player = new SoundPlayer(() =>
        {
            opened++;
            return new RecordingAudioPort();
        });
        Assert.Null(player.Play([SoundKind.AgentStarts], new SoundSettings(true, 50)));
        Assert.Null(player.Play([SoundKind.AgentStarts], new SoundSettings(false, 0)));
        Assert.Equal(0, opened);
    }

    [Fact]
    public void The_port_is_opened_once()
    {
        var opened = 0;
        var port = new RecordingAudioPort();
        var player = new SoundPlayer(() =>
        {
            opened++;
            return port;
        });
        player.Play([SoundKind.AgentStarts], On);
        player.Play([SoundKind.TestGreen], On);
        Assert.Equal(1, opened);
        Assert.Equal(2, port.Played.Count);
    }

    [Fact]
    public void A_port_that_throws_on_play_gives_one_note_and_no_more_calls()
    {
        // US4 sc.1, SC-006.
        var port = new ThrowingAudioPort();
        var player = new SoundPlayer(() => port);
        Assert.Equal(SoundPlayer.UnavailableNote, player.Play([SoundKind.AgentStarts, SoundKind.TestRed], On));
        Assert.Null(player.Play([SoundKind.AgentStarts], On));
        Assert.Null(player.Play([SoundKind.TestGreen], On));
        Assert.Equal(1, port.Calls);
        Assert.False(player.Available);
    }

    [Fact]
    public void A_device_that_fails_to_open_gives_one_note()
    {
        var opened = 0;
        var player = new SoundPlayer(() =>
        {
            opened++;
            throw new InvalidOperationException("no audio device");
        });
        Assert.Equal(SoundPlayer.UnavailableNote, player.Play([SoundKind.AgentStarts], On));
        Assert.Null(player.Play([SoundKind.AgentStarts], On));
        Assert.Equal(1, opened);
    }

    [Fact]
    public void Nothing_to_play_opens_nothing()
    {
        var opened = 0;
        var player = new SoundPlayer(() =>
        {
            opened++;
            return new RecordingAudioPort();
        });
        Assert.Null(player.Play([], On));
        Assert.Equal(0, opened);
        Assert.True(player.Available);
    }
}
