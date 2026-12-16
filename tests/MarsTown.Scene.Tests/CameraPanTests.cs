namespace MarsTown.Scene.Tests;

/// <summary>Task T044, US7: the middle-button drag moves the view with the mouse (FR-017).</summary>
public class CameraPanTests
{
    [Fact]
    public void Us7_sc1_a_drag_moves_every_point_by_the_mouse_delta()
    {
        var camera = Camera.Default.Drag(new Point2(600, 300), new Point2(650, 280));

        foreach (var world in new[] { new Point2(0, 0), new Point2(600, 300), new Point2(1000, 700) })
        {
            var before = Camera.Default.ToScreen(world);
            Assert.Equal(new Point2(before.X + 50, before.Y - 20), camera.ToScreen(world));
        }
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(4)]
    public void A_drag_keeps_the_grab_point_under_the_mouse_after_a_zoom(int steps)
    {
        var zoomed = Camera.Default.Zoom(steps);
        var start = new Point2(500, 250);
        var grabbed = zoomed.ToWorld(start);

        var dragged = zoomed.Drag(start, new Point2(530, 210));

        var at = dragged.ToScreen(grabbed);
        Assert.InRange(at.X, 529, 531);
        Assert.InRange(at.Y, 209, 211);
    }

    [Fact]
    public void No_movement_gives_the_same_camera()
    {
        var camera = Camera.Default.Pan(Direction.Up).Zoom(2);

        Assert.Equal(camera, camera.Drag(new Point2(10, 10), new Point2(10, 10)));
    }
}
