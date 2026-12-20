using MarsTown.Scene.Menu;

namespace MarsTown.Scene.Tests.Floyd;

public sealed class CameraIsOverBoardMenuTests
{
    [Fact]
    public void Mouse_over_menu_polygon_is_not_over_board()
    {
        var menu = new PolygonPrimitive(
            "menu:dialog",
            MenuLayout.Kind,
            "body",
            [new Point2(0, 0), new Point2(50, 0), new Point2(50, 50), new Point2(0, 50)],
            Fill.Solid,
            new Rgba(0, 0, 0),
            new Rgba(0, 0, 0),
            false);
        var scene = new Scene(100, 100, [menu], null);

        Assert.False(Camera.Default.IsOverBoard(new Point2(25, 25), scene));
    }
}
