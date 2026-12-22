using MarsTown.Scene;
using MarsTown.Sound;

namespace MarsTown.Game.Tests;

/// <summary>Performance: the sound settings file is written at most once a frame, however many wheel notches or M presses.</summary>
public sealed class GameSoundWriteTests
{
    private readonly List<SoundSettings> written = [];

    private sealed class SilentPort : IAudioPort
    {
        public void Play(SoundKind kind, float volume)
        {
        }
    }

    private GameSound NewSound() => new(SoundSettings.Default, s =>
    {
        written.Add(s);
        return true;
    }, () => new SilentPort());

    private static Point2 Center(MapSession session)
    {
        var box = SoundControl.Box(session.Size);
        return new Point2(box.Left + (box.Width / 2), box.Top + (box.Height / 2));
    }

    [Fact]
    public void Ten_wheel_notches_in_a_frame_write_the_file_once_with_the_last_volume()
    {
        var session = new MapSession(() => new ColonySnapshot("{}", "[]"));
        var sound = NewSound();
        sound.Update(session, TimeSpan.Zero);

        for (var i = 0; i < 10; i++)
        {
            Assert.True(sound.Wheel(i < 7 ? 1 : -1, Center(session), session));
        }

        Assert.True(sound.Key(session));
        Assert.Equal(new SoundSettings(false, 70), sound.Settings);
        Assert.Equal(new SoundControlState(false, 70), session.Sound);

        sound.Update(session, TimeSpan.FromMilliseconds(16));
        sound.Update(session, TimeSpan.FromMilliseconds(32));

        Assert.Equal([new SoundSettings(false, 70)], written);
    }
}
