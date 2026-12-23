using MarsTown.Game.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// Pins the list panel's box, at most 760 by 560 and 20 px inside the window, centered with the halves rounded toward
/// zero, before its centering is merged with the project dialog's copy.
/// </summary>
public sealed class PanelBoxPinTests
{
    [Theory]
    [InlineData(1280, 720, 260, 80, 760, 560)]
    [InlineData(641, 481, 20, 20, 601, 441)]
    [InlineData(1921, 1081, 580, 260, 760, 560)]
    [InlineData(801, 601, 20, 20, 760, 560)]
    [InlineData(37, 41, 20, 20, -3, 1)]
    [InlineData(39, 40, 20, 20, -1, 0)]
    public void The_panel_is_centered_in_the_window(int width, int height, int left, int top, int boxWidth, int boxHeight)
    {
        Assert.Equal(new Bounds(left, top, left + boxWidth, top + boxHeight), BeaconPanel.Box(new SceneSize(width, height)));
    }
}
