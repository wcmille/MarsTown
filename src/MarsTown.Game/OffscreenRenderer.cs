using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game;

/// <summary>
/// Draws into an off-screen render target on a hidden window and reads the pixels back (research R1).
/// MonoGame allows one game per process at a time and binds itself to the thread that first made one,
/// so every render runs, one at a time, on a single render thread.
/// </summary>
public static class OffscreenRenderer
{
    private const uint SdlWindowShown = 0x00000004;
    private static readonly BlockingCollection<Action> Work = StartRenderThread();

    /// <summary>True when the window of the last render was never shown.</summary>
    public static bool LastWindowWasHidden { get; private set; }

    public static RgbaImage Render(int width, int height, Action<GraphicsDevice> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        var done = new TaskCompletionSource<RgbaImage>();
        Work.Add(() =>
        {
            try
            {
                done.SetResult(RenderHere(width, height, draw));
            }
            catch (Exception e)
            {
                done.SetException(e);
            }
        });
        return done.Task.GetAwaiter().GetResult();
    }

    private static RgbaImage RenderHere(int width, int height, Action<GraphicsDevice> draw)
    {
        using var game = new HiddenGame();
        game.RunOneFrame();
        LastWindowWasHidden = (SDL_GetWindowFlags(game.Window.Handle) & SdlWindowShown) == 0;

        var device = game.GraphicsDevice;
        using var target = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.None);
        device.SetRenderTarget(target);
        draw(device);
        device.SetRenderTarget(null);

        var rgba = new byte[width * height * 4];
        target.GetData(rgba);
        return new RgbaImage(width, height, rgba);
    }

    private static BlockingCollection<Action> StartRenderThread()
    {
        var work = new BlockingCollection<Action>();
        var thread = new Thread(() =>
        {
            foreach (var item in work.GetConsumingEnumerable())
            {
                item();
            }
        })
        {
            IsBackground = true,
            Name = "MarsTown render",
        };
        thread.Start();
        return work;
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern uint SDL_GetWindowFlags(IntPtr window);

    private sealed class HiddenGame : Microsoft.Xna.Framework.Game
    {
        public HiddenGame()
        {
            _ = new GraphicsDeviceManager(this)
            {
                PreferredBackBufferWidth = 16,
                PreferredBackBufferHeight = 16,
                SynchronizeWithVerticalRetrace = false,
            };
            IsMouseVisible = false;
        }
    }
}
