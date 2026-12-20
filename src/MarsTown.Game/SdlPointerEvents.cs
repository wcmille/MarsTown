using System.Runtime.InteropServices;
using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>
/// Feeds an <see cref="InputQueue"/> from SDL's mouse events, which MonoGame's DesktopGL backend pumps but does not
/// expose. An event watch sees each event as it is queued, with the position it happened at.
/// </summary>
public sealed class SdlPointerEvents : IDisposable
{
    private const int Motion = 0x400;
    private const int ButtonDown = 0x401;
    private const int ButtonUp = 0x402;

    /// <summary>Byte offsets in SDL_MouseButtonEvent; x and y sit at the same place in SDL_MouseMotionEvent.</summary>
    private const int ButtonOffset = 16;
    private const int XOffset = 20;
    private const int YOffset = 24;

    private readonly InputQueue queue;
    private readonly EventWatch watch;
    private bool disposed;

    public SdlPointerEvents(InputQueue queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        this.queue = queue;
        watch = OnEvent;
        SDL_AddEventWatch(watch, IntPtr.Zero);
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EventWatch(IntPtr userData, IntPtr sdlEvent);

    public void Dispose()
    {
        if (!disposed)
        {
            disposed = true;
            SDL_DelEventWatch(watch, IntPtr.Zero);
        }
    }

    internal static MouseButton? MapButton(byte sdlButton) => sdlButton switch
    {
        1 => MouseButton.Left,
        2 => MouseButton.Middle,
        3 => MouseButton.Right,
        _ => null,
    };

    private int OnEvent(IntPtr userData, IntPtr sdlEvent)
    {
        var type = Marshal.ReadInt32(sdlEvent);
        if (type is not (Motion or ButtonDown or ButtonUp))
        {
            return 1;
        }

        var at = new Point2(Marshal.ReadInt32(sdlEvent, XOffset), Marshal.ReadInt32(sdlEvent, YOffset));
        MouseButton button;
        if (type == Motion)
        {
            button = MouseButton.Left;
        }
        else if (MapButton(Marshal.ReadByte(sdlEvent, ButtonOffset)) is MouseButton mapped)
        {
            button = mapped;
        }
        else
        {
            return 1;
        }

        queue.Add(new PointerEvent(type switch { Motion => PointerKind.Move, ButtonDown => PointerKind.Down, _ => PointerKind.Up }, button, at));
        return 1;
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern void SDL_AddEventWatch(EventWatch filter, IntPtr userData);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern void SDL_DelEventWatch(EventWatch filter, IntPtr userData);
}
