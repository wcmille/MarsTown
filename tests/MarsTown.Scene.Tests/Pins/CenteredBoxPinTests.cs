using MarsTown.Scene.Menu;

namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins the project dialog's box, 480 by 376 centered in the window with the halves rounded toward zero, before its
/// centering is merged with the game's beacon panel's copy.
/// </summary>
public class CenteredBoxPinTests
{
    [Theory]
    [InlineData(1280, 720, 400, 172)]
    [InlineData(641, 481, 80, 52)]
    [InlineData(1921, 1081, 720, 352)]
    [InlineData(401, 301, -39, -37)]
    public void The_dialog_is_centered_in_the_window(int width, int height, int left, int top)
    {
        Assert.Equal(new Bounds(left, top, left + 480, top + 376), MenuLayout.Dialog(new SceneSize(width, height)));
    }
}
