namespace MarsTown.Scene.Tests;

/// <summary>Task T046, US7: the view never leaves less than 96 px of the board inside the map area (FR-018, D4).</summary>
public class CameraLimitTests
{
    private static readonly Scene Scene = SceneBuilder.Build(ColonyReader.Read(Fixture.Text("three-specs.json")));

    [Fact]
    public void The_board_bounds_are_the_bounding_box_of_the_ground()
    {
        var ground = Scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Kind == "ground").SelectMany(p => p.Points).ToList();

        Assert.Equal(new Bounds(ground.Min(p => p.X), ground.Min(p => p.Y), ground.Max(p => p.X), ground.Max(p => p.Y)), Scene.BoardBounds);
    }

    [Fact]
    public void The_map_area_is_the_scene_above_the_ticker_strip()
    {
        Assert.Equal(new Bounds(0, 0, SceneBuilder.Width, SceneBuilder.Height - SceneBuilder.TickerStripHeight), Scene.MapArea);
    }

    [Fact]
    public void Us7_sc2_after_every_drag_key_and_zoom_at_least_96_px_of_the_board_stay_in_the_map_area()
    {
        var random = new Random(4);
        var camera = Camera.Default;
        for (var i = 0; i < 2000; i++)
        {
            camera = (random.Next(4) switch
            {
                0 => camera.Drag(new Point2(640, 300), new Point2(640 + random.Next(-900, 900), 300 + random.Next(-600, 600))),
                1 => camera.Pan((Direction)random.Next(4)),
                2 => camera.Zoom(-random.Next(1, 4)),
                _ => camera.Zoom(random.Next(1, 4)),
            }).Limit(Scene.BoardBounds!.Value, Scene.MapArea);
            AssertVisible(camera, Scene.BoardBounds!.Value, Scene.MapArea);
        }
    }

    [Fact]
    public void Us7_sc2_a_drag_past_the_limit_stops_there_and_does_not_jump_back()
    {
        var board = Scene.BoardBounds!.Value;
        var far = Camera.Default.Drag(new Point2(600, 300), new Point2(-5000, 300)).Limit(board, Scene.MapArea);
        var further = far.Drag(new Point2(600, 300), new Point2(-200, 300)).Limit(board, Scene.MapArea);

        Assert.Equal(Camera.MinVisible, far.ToScreen(new Point2(board.Right, 0)).X);
        Assert.Equal(far, further);
        Assert.Equal(far.OffsetX + 10, far.Drag(new Point2(0, 0), new Point2(10, 0)).Limit(board, Scene.MapArea).OffsetX);
    }

    [Theory]
    [InlineData(Direction.Right)]
    [InlineData(Direction.Left)]
    [InlineData(Direction.Up)]
    [InlineData(Direction.Down)]
    public void Us7_sc3_an_arrow_key_toward_the_edge_at_the_limit_changes_nothing(Direction direction)
    {
        var camera = Camera.Default;
        for (var i = 0; i < 200; i++)
        {
            camera = camera.Pan(direction).Limit(Scene.BoardBounds!.Value, Scene.MapArea);
        }

        Assert.Equal(camera, camera.Pan(direction).Limit(Scene.BoardBounds!.Value, Scene.MapArea));
    }

    [Fact]
    public void Us7_sc4_a_zoom_out_that_moves_the_limit_brings_the_view_back()
    {
        var board = Scene.BoardBounds!.Value;
        var atLimit = Camera.Default.Zoom(10).Drag(new Point2(0, 0), new Point2(-10000, -10000)).Limit(board, Scene.MapArea);

        var zoomedOut = atLimit.Zoom(-15);
        var limited = zoomedOut.Limit(board, Scene.MapArea);

        Assert.NotEqual(zoomedOut, limited);
        AssertVisible(limited, board, Scene.MapArea);
    }

    [Fact]
    public void An_empty_colony_obeys_the_same_limit()
    {
        var empty = SceneBuilder.Build(ColonyView.Empty);
        var camera = Camera.Default.Drag(new Point2(0, 0), new Point2(9000, 9000)).Limit(empty.BoardBounds!.Value, empty.MapArea);

        AssertVisible(camera, empty.BoardBounds!.Value, empty.MapArea);
    }

    [Fact]
    public void The_default_view_is_inside_the_limit()
    {
        Assert.Equal(Camera.Default, Camera.Default.Limit(Scene.BoardBounds!.Value, Scene.MapArea));
    }

    internal static void AssertVisible(Camera camera, Bounds board, Bounds area)
    {
        var topLeft = camera.ToScreen(new Point2(board.Left, board.Top));
        var bottomRight = camera.ToScreen(new Point2(board.Right, board.Bottom));
        var visibleX = Math.Min(bottomRight.X, area.Right) - Math.Max(topLeft.X, area.Left);
        var visibleY = Math.Min(bottomRight.Y, area.Bottom) - Math.Max(topLeft.Y, area.Top);
        Assert.True(visibleX >= Math.Min(Camera.MinVisible, bottomRight.X - topLeft.X), $"only {visibleX} px of the board visible across ({camera})");
        Assert.True(visibleY >= Math.Min(Camera.MinVisible, bottomRight.Y - topLeft.Y), $"only {visibleY} px of the board visible down ({camera})");
    }
}
