namespace MarsTown.Scene.Tests;

/// <summary>Task T048, US8: the wheel zooms about the mouse over the board, else about the map-area center (FR-019).</summary>
public class CameraZoomAtTests
{
    private static readonly Scene Scene = SceneBuilder.Build(ColonyReader.Read(Fixture.Text("three-specs.json")));

    private static Point2 BuildingPoint()
    {
        var tile = Layout.BuildingTile(0);
        return Layout.Project(tile.X + 1, tile.Y + 1);
    }

    [Theory]
    [InlineData(1, 1.0)]
    [InlineData(1, 0.7)]
    [InlineData(-1, 1.5)]
    [InlineData(3, 1.2)]
    [InlineData(-2, 2.0)]
    public void Us8_sc1_the_point_under_the_mouse_stays_within_1_px(int steps, double scale)
    {
        foreach (var world in new[] { BuildingPoint(), Layout.Project(0, 0), Layout.Project(4, 2), Layout.Project(1, 5) })
        {
            var camera = new Camera(0, 0, 1).Zoom((int)Math.Round((scale - 1) * 10));
            var mouse = camera.ToScreen(world);
            if (!Scene.MapArea.Contains(mouse))
            {
                continue;
            }

            var zoomed = camera.ZoomAt(steps, mouse, Scene);

            Assert.Equal(Math.Clamp(Math.Round(camera.Scale + (0.1 * steps), 1), 0.5, 2), zoomed.Scale, 3);
            var after = zoomed.ToScreen(world);
            Assert.InRange(after.X, mouse.X - 1, mouse.X + 1);
            Assert.InRange(after.Y, mouse.Y - 1, mouse.Y + 1);
        }
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(640, 700)]
    [InlineData(-20, 300)]
    [InlineData(2000, 300)]
    public void Us8_sc2_off_the_board_over_the_ticker_or_outside_the_window_the_zoom_is_about_the_map_area_center(int x, int y)
    {
        var area = Scene.MapArea;
        var center = new Point2((area.Left + area.Right) / 2, (area.Top + area.Bottom) / 2);
        var world = Camera.Default.ToWorld(center);

        var zoomed = Camera.Default.ZoomAt(2, new Point2(x, y), Scene);

        Assert.Equal(1.2, zoomed.Scale, 3);
        var after = zoomed.ToScreen(world);
        Assert.InRange(after.X, center.X - 1, center.X + 1);
        Assert.InRange(after.Y, center.Y - 1, center.Y + 1);
    }

    [Theory]
    [InlineData(20, 1)]
    [InlineData(-5, -1)]
    public void Us8_sc3_at_the_scale_limit_the_camera_is_unchanged_offset_included(int toLimit, int further)
    {
        var camera = Camera.Default.Zoom(toLimit).Drag(new Point2(0, 0), new Point2(13, -7));

        Assert.Equal(camera, camera.ZoomAt(further, BuildingPoint(), Scene));
    }

    [Fact]
    public void Us8_sc4_the_limit_applies_after_the_zoom()
    {
        var board = Scene.BoardBounds!.Value;
        var camera = Camera.Default.Zoom(10).Drag(new Point2(0, 0), new Point2(-10000, -10000)).Limit(board, Scene.MapArea);

        var zoomed = camera.ZoomAt(-15, new Point2(5, 5), Scene);

        Assert.Equal(zoomed, zoomed.Limit(board, Scene.MapArea));
        CameraLimitTests.AssertVisible(zoomed, board, Scene.MapArea);
    }

    [Fact]
    public void Over_the_board_means_over_the_ground_or_an_object_body()
    {
        var core = Layout.Project(0, 0);

        Assert.True(Camera.Default.IsOverBoard(BuildingPoint(), Scene));
        Assert.True(Camera.Default.IsOverBoard(core with { Y = core.Y - 30 }, Scene));
        Assert.False(Camera.Default.IsOverBoard(new Point2(5, 5), Scene));
        Assert.False(Camera.Default.IsOverBoard(new Point2(-5, 300), Scene));
        Assert.False(Camera.Default.IsOverBoard(new Point2(640, 700), Scene));
    }
}
