using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>
/// The window's size and full-screen state (US11): held at the minimum, a zero size (minimized) ignored, and the windowed
/// size remembered while full screen so F11 goes back to it (D9).
/// </summary>
public sealed class WindowSize
{
    /// <summary>The smallest window the map is drawn in (US11, D8).</summary>
    public static readonly SceneSize Minimum = new(640, 480);

    private SceneSize windowed = SceneSize.Default;

    /// <summary>The size in back-buffer pixels. Starts at 1280 by 720 (D10).</summary>
    public SceneSize Size { get; private set; } = SceneSize.Default;

    /// <summary>True while the window is full screen (F11, D9).</summary>
    public bool FullScreen { get; private set; }

    /// <summary>The window became <paramref name="width"/> by <paramref name="height"/>; true when <see cref="Size"/> changed.</summary>
    public bool Resize(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        var size = new SceneSize(Math.Max(width, Minimum.Width), Math.Max(height, Minimum.Height));
        var changed = size != Size;
        Size = size;
        if (!FullScreen)
        {
            windowed = size;
        }

        return changed;
    }

    /// <summary>F11: full screen at <paramref name="display"/>, or back to the remembered windowed size; true when <see cref="Size"/> changed.</summary>
    public bool ToggleFullScreen(SceneSize display)
    {
        var back = windowed;
        FullScreen = !FullScreen;
        return Resize(FullScreen ? display.Width : back.Width, FullScreen ? display.Height : back.Height);
    }

    /// <summary>Takes the full-screen state and the remembered windowed size of <paramref name="old"/>; the size itself is set by <see cref="Resize"/>.</summary>
    public void TakeModeFrom(WindowSize old)
    {
        ArgumentNullException.ThrowIfNull(old);
        (FullScreen, windowed) = (old.FullScreen, old.windowed);
    }
}
