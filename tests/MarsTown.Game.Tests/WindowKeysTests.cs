using MarsTown.Game.Desk;
using MarsTown.Game.Menu;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game.Tests;

/// <summary>The window's keys for the menu (016 D11) and the beacons (006 FR-020, D2), moved from MenuWiringTests and BeaconControllerTests.</summary>
public sealed class WindowKeysTests
{
    [Theory]
    [InlineData(Keys.Up, MenuKey.Up)]
    [InlineData(Keys.Down, MenuKey.Down)]
    [InlineData(Keys.Home, MenuKey.Home)]
    [InlineData(Keys.End, MenuKey.End)]
    [InlineData(Keys.PageUp, MenuKey.PageUp)]
    [InlineData(Keys.PageDown, MenuKey.PageDown)]
    [InlineData(Keys.Enter, MenuKey.Enter)]
    [InlineData(Keys.Escape, MenuKey.Escape)]
    [InlineData(Keys.F2, MenuKey.F2)]
    public void The_window_keys_map_to_menu_keys(Keys key, MenuKey expected)
    {
        Assert.Equal(expected, WindowKeys.Menu(key));
        Assert.Null(WindowKeys.Menu(Keys.B));
    }

    [Theory]
    [InlineData(Keys.B, false, BeaconKey.Next)]
    [InlineData(Keys.B, true, BeaconKey.Previous)]
    [InlineData(Keys.Enter, false, BeaconKey.Enter)]
    [InlineData(Keys.Escape, false, BeaconKey.Escape)]
    public void The_keys_are_B_Shift_B_Enter_and_Escape(Keys key, bool shift, BeaconKey expected)
    {
        Assert.Equal(expected, WindowKeys.Beacon(key, shift));
    }

    [Fact]
    public void There_is_no_D_key()
    {
        Assert.Null(WindowKeys.Beacon(Keys.D, shift: false));
    }
}
