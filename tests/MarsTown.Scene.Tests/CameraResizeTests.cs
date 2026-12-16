using MarsTown.Scene.Tests.Scenarios;

namespace MarsTown.Scene.Tests;

/// <summary>Task T072, US11: a resize keeps the focus at the center of the map area; limit, zoom and tooltip use the new size (FR-026).</summary>
public class CameraResizeTests
{
    private static Scene Sized(int width, int height) =>
        SceneBuilder.Build(ColonyReader.Read(Fixture.Text("three-specs.json")), [], new SceneSize(width, height));

    private static Point2 CenterOf(Bounds area) => new((area.Left + area.Right) / 2, (area.Top + area.Bottom) / 2);

    [Theory]
    [InlineData(1920, 1080, 0, 0, 1.0)]
    [InlineData(800, 600, 50, -30, 1.5)]
    [InlineData(3440, 1440, -100, 20, 0.7)]
    [InlineData(1080, 1920, 10, 10, 2.0)]
    public void Us11_sc3_the_world_point_at_the_center_stays_at_the_center(int width, int height, int dx, int dy, double scale)
    {
        var before = Sized(SceneBuilder.Width, SceneBuilder.Height).MapArea;
        var after = Sized(width, height).MapArea;
        var camera = new Camera(dx, dy, scale);
        var world = camera.ToWorld(CenterOf(before));

        var resized = camera.Resize(before, after);

        var at = resized.ToScreen(world);
        Assert.Equal(scale, resized.Scale);
        Assert.InRange(at.X, CenterOf(after).X - 1, CenterOf(after).X + 1);
        Assert.InRange(at.Y, CenterOf(after).Y - 1, CenterOf(after).Y + 1);
    }

    [Fact]
    public void Us11_sc2_at_the_minimum_size_the_limit_keeps_the_board_visible()
    {
        var scene = Sized(640, 480);
        var camera = Camera.Default.Drag(new Point2(0, 0), new Point2(-8000, -8000)).Limit(scene.BoardBounds!.Value, scene.MapArea);

        CameraLimitTests.AssertVisible(camera, scene.BoardBounds!.Value, scene.MapArea);
    }

    [Fact]
    public void Us11_sc2_zoom_about_the_mouse_uses_the_new_map_area()
    {
        var scene = Sized(800, 600);
        var center = CenterOf(scene.MapArea);
        var world = Camera.Default.ToWorld(center);

        var zoomed = Camera.Default.ZoomAt(2, new Point2(790, 590), scene);

        var at = zoomed.ToScreen(world);
        Assert.InRange(at.X, center.X - 1, center.X + 1);
        Assert.InRange(at.Y, center.Y - 1, center.Y + 1);
    }

    [Fact]
    public void The_tooltip_stays_inside_an_800_wide_window()
    {
        var box = Tooltip.Primitives("A long name for a building", new Point2(795, 100), 800).OfType<PolygonPrimitive>().Single();

        Assert.True(box.Points.Max(p => p.X) <= 800);
    }
}
