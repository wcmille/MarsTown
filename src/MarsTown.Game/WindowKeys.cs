using MarsTown.Game.Desk;
using MarsTown.Game.Menu;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game;

/// <summary>The window's MonoGame keys as the menu and the beacons name them, so neither needs MonoGame.</summary>
public static class WindowKeys
{
    /// <summary>The menu key of a window key, or null (016 D11: F2 opens).</summary>
    public static MenuKey? Menu(Keys key) => key switch
    {
        Keys.Up => MenuKey.Up,
        Keys.Down => MenuKey.Down,
        Keys.Home => MenuKey.Home,
        Keys.End => MenuKey.End,
        Keys.PageUp => MenuKey.PageUp,
        Keys.PageDown => MenuKey.PageDown,
        Keys.Enter => MenuKey.Enter,
        Keys.Escape => MenuKey.Escape,
        Keys.F2 => MenuKey.F2,
        _ => null,
    };

    /// <summary>The beacon key of a pressed key, or null; there is no D key (006 D2).</summary>
    public static BeaconKey? Beacon(Keys key, bool shift) => key switch
    {
        Keys.B => shift ? BeaconKey.Previous : BeaconKey.Next,
        Keys.Enter => BeaconKey.Enter,
        Keys.Escape => BeaconKey.Escape,
        _ => null,
    };
}
