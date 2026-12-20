using System.Runtime.InteropServices;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>004 US14: events SDL queues reach the input queue, with their buttons and positions. No window is opened.</summary>
public class SdlPointerEventsTests
{
    private const uint Events = 0x4000;

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int SDL_InitSubSystem(uint flags);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern void SDL_QuitSubSystem(uint flags);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int SDL_PushEvent(byte[] sdlEvent);

    private static void Push(int type, byte button, int x, int y)
    {
        var sdlEvent = new byte[56];
        BitConverter.GetBytes(type).CopyTo(sdlEvent, 0);
        sdlEvent[16] = button;
        BitConverter.GetBytes(x).CopyTo(sdlEvent, 20);
        BitConverter.GetBytes(y).CopyTo(sdlEvent, 24);
        _ = SDL_PushEvent(sdlEvent);
    }

    [Fact]
    public void A_press_a_move_and_a_release_arrive_in_order_with_their_positions()
    {
        Assert.Equal(0, SDL_InitSubSystem(Events));
        try
        {
            var queue = new InputQueue();
            using (new SdlPointerEvents(queue))
            {
                Push(0x401, 2, 10, 20);
                Push(0x400, 0, 30, 40);
                Push(0x402, 1, 50, 60);
            }

            Push(0x401, 1, 70, 80);

            var events = queue.Take();
            Assert.Equal(new PointerEvent(PointerKind.Down, MouseButton.Middle, new Point2(10, 20)), events[0]);
            Assert.Equal((PointerKind.Move, new Point2(30, 40)), (events[1].Kind, events[1].At));
            Assert.Equal(new PointerEvent(PointerKind.Up, MouseButton.Left, new Point2(50, 60)), events[2]);
            Assert.Equal(3, events.Count);
        }
        finally
        {
            SDL_QuitSubSystem(Events);
        }
    }

    [Fact]
    public void Extra_mouse_buttons_are_ignored()
    {
        Assert.Equal(0, SDL_InitSubSystem(Events));
        try
        {
            var queue = new InputQueue();
            using (new SdlPointerEvents(queue))
            {
                Push(0x401, 4, 10, 20);
                Push(0x402, 5, 30, 40);
            }

            Assert.Empty(queue.Take());
        }
        finally
        {
            SDL_QuitSubSystem(Events);
        }
    }
}
