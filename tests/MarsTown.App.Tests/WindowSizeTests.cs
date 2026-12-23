using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>The window's size and full-screen state (US11), apart from the session's camera and scene.</summary>
public sealed class WindowSizeTests
{
    private static readonly SceneSize Display = new(2560, 1440);

    [Fact]
    public void A_resize_says_whether_the_size_changed()
    {
        var window = new WindowSize();

        Assert.True(window.Resize(1000, 700));
        Assert.False(window.Resize(1000, 700));
        Assert.False(window.Resize(0, 700));
        Assert.Equal(new SceneSize(1000, 700), window.Size);
    }

    [Fact]
    public void A_size_below_the_minimum_is_held_on_each_axis()
    {
        var window = new WindowSize();

        window.Resize(639, 900);
        Assert.Equal(new SceneSize(640, 900), window.Size);
        window.Resize(900, 479);
        Assert.Equal(new SceneSize(900, 480), window.Size);
    }

    [Fact]
    public void Full_screen_and_back_returns_to_the_windowed_size_and_says_it_changed()
    {
        var window = new WindowSize();
        window.Resize(1000, 700);

        Assert.True(window.ToggleFullScreen(Display));
        Assert.Equal(Display, window.Size);
        Assert.True(window.ToggleFullScreen(Display));
        Assert.Equal(new SceneSize(1000, 700), window.Size);
        Assert.False(window.FullScreen);
    }

    [Fact]
    public void Taking_the_mode_keeps_the_size_and_takes_full_screen_and_the_windowed_size()
    {
        var old = new WindowSize();
        old.Resize(1000, 700);
        old.ToggleFullScreen(Display);
        var next = new WindowSize();

        next.TakeModeFrom(old);

        Assert.Equal(SceneSize.Default, next.Size);
        Assert.True(next.FullScreen);
        next.ToggleFullScreen(Display);
        Assert.Equal(new SceneSize(1000, 700), next.Size);
    }
}
