namespace MarsTown.Scene.Tests;

/// <summary>Tasks T036-T037: arrow keys and wheel move the view; hovering shows a shortened label's full name (research R7).</summary>
public class CameraHoverTests
{
    [Fact]
    public void The_default_camera_leaves_points_where_they_are()
    {
        Assert.Equal(new Point2(100, 50), Camera.Default.ToScreen(new Point2(100, 50)));
    }

    [Theory]
    [InlineData(Direction.Left, 32, 0)]
    [InlineData(Direction.Right, -32, 0)]
    [InlineData(Direction.Up, 0, 32)]
    [InlineData(Direction.Down, 0, -32)]
    public void An_arrow_key_moves_the_view_one_step(Direction direction, int dx, int dy)
    {
        Assert.Equal(new Point2(100 + dx, 50 + dy), Camera.Default.Pan(direction).ToScreen(new Point2(100, 50)));
    }

    [Fact]
    public void The_wheel_zooms_about_the_screen_center()
    {
        var camera = Camera.Default.Zoom(5);

        Assert.Equal(1.5, camera.Scale, 3);
        Assert.Equal(new Point2(640, 360), camera.ToScreen(new Point2(640, 360)));
        Assert.Equal(new Point2(640 + 150, 360), camera.ToScreen(new Point2(740, 360)));
    }

    [Theory]
    [InlineData(100, 2.0)]
    [InlineData(-100, 0.5)]
    public void Zoom_is_clamped_to_half_and_double(int steps, double scale)
    {
        Assert.Equal(scale, Camera.Default.Zoom(steps).Scale, 3);
    }

    [Fact]
    public void The_same_camera_gives_the_same_screen_points_and_maps_back()
    {
        var camera = Camera.Default.Pan(Direction.Left).Zoom(-2);
        var screen = camera.ToScreen(new Point2(300, 200));

        Assert.Equal(screen, camera.Pan(Direction.Right).Pan(Direction.Left).ToScreen(new Point2(300, 200)));
        Assert.Equal(new Point2(300, 200), camera.ToWorld(screen));
    }

    [Fact]
    public void Hovering_over_a_building_with_a_shortened_label_gives_its_full_name()
    {
        var feature = new FeatureView("004-map-ui-shell", 4, "Map, UI Shell and Watney's Data Core", "Planned", true, "solid", 4, 6, false, 0.4);
        var view = ColonyView.Empty with { Features = [feature], Agents = [new AgentView("Hodor", "house:hodor", null)] };
        var scene = SceneBuilder.Build(view, []);
        var tile = Layout.BuildingTile(0);
        var inside = Layout.Project(tile.X + 1, tile.Y + 1);

        Assert.Equal("004 Map, UI Shell and Watney's Data Core · 10 tasks", Hover.At(scene, view, inside));
        var house = Layout.HouseTile(0);
        Assert.Equal("Hodor", Hover.At(scene, view, Layout.Project(house.X, house.Y) with { Y = Layout.Project(house.X, house.Y).Y + 16 }));
        Assert.Null(Hover.At(scene, view, new Point2(5, 5)));
    }
}
