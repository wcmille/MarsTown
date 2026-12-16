using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>Task T038: the window's state. The scene is rebuilt from the latest colony JSON every 2 seconds and on focus (FR-001).</summary>
public sealed class MapSessionTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-session-" + Guid.NewGuid().ToString("N"));
    private string colony = Fixture("three-specs.json");
    private int reads;

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_first_update_builds_the_scene_from_the_source()
    {
        var session = NewSession();

        Assert.True(session.Update(TimeSpan.Zero, focused: false));
        Assert.Equal(SceneBuilder.Build(ColonyReader.Read(colony)), session.Scene);
    }

    [Fact]
    public void The_scene_is_rebuilt_every_two_seconds_and_follows_the_source()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        colony = Fixture("progress.json");

        Assert.False(session.Update(TimeSpan.FromSeconds(1.9), focused: false));
        Assert.Equal(SceneBuilder.Build(ColonyReader.Read(Fixture("three-specs.json"))), session.Scene);
        Assert.True(session.Update(TimeSpan.FromSeconds(2), focused: false));
        Assert.Equal(SceneBuilder.Build(ColonyReader.Read(colony)), session.Scene);
        Assert.Equal(2, reads);
    }

    [Fact]
    public void Gaining_focus_rebuilds_at_once()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);

        Assert.True(session.Update(TimeSpan.FromSeconds(0.5), focused: true));
    }

    [Fact]
    public void Arrow_keys_and_the_wheel_move_the_camera()
    {
        var session = NewSession();

        session.Key(Direction.Left);
        session.Wheel(2);

        Assert.Equal(new Camera(Camera.PanStep, 0, 1.2), session.Camera);
    }

    [Fact]
    public void Hover_looks_through_the_camera()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        session.Key(Direction.Left);
        var tile = Layout.BuildingTile(0);
        var world = Layout.Project(tile.X + 1, tile.Y + 1);

        Assert.Equal("001 Alpha", session.HoverAt(session.Camera.ToScreen(world)));
        Assert.Null(session.HoverAt(new Point2(2, 2)));
    }

    [Fact]
    public void A_folder_without_specs_shows_the_plain_message_and_is_left_unchanged()
    {
        Directory.CreateDirectory(folder);
        var before = Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories);

        var session = MapSession.ForFolder(folder);
        session.Update(TimeSpan.Zero, focused: false);

        Assert.Equal(FolderCheck.NotAProjectFolder, session.Scene.Banner);
        Assert.Equal(before, Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void Us7_sc1_a_middle_drag_moves_the_camera_and_stays_on_release()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);

        session.BeginDrag(MouseButton.Middle, new Point2(600, 300));
        session.DragTo(new Point2(650, 280));
        session.EndDrag();
        session.DragTo(new Point2(700, 400));

        Assert.Equal(new Camera(50, -20, 1), session.Camera);
        Assert.False(session.IsDragging);
    }

    [Theory]
    [InlineData(MouseButton.Left)]
    [InlineData(MouseButton.Right)]
    public void Us7_sc5_a_left_or_right_drag_does_not_move_the_view(MouseButton button)
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);

        session.BeginDrag(button, new Point2(600, 300));
        session.DragTo(new Point2(650, 280));

        Assert.Equal(Camera.Default, session.Camera);
        Assert.False(session.IsDragging);
    }

    [Fact]
    public void A_drag_past_the_board_stops_at_the_limit()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);

        session.BeginDrag(MouseButton.Middle, new Point2(600, 300));
        session.DragTo(new Point2(-9000, 300));

        Assert.Equal(session.Camera, session.Camera.Limit(session.Scene.BoardBounds!.Value, session.Scene.MapArea));
        Assert.NotEqual(-9600, session.Camera.OffsetX);
    }

    [Fact]
    public void The_wheel_zooms_about_the_mouse()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        var tile = Layout.BuildingTile(0);
        var world = Layout.Project(tile.X + 1, tile.Y + 1);

        session.Wheel(3, world);

        var after = session.Camera.ToScreen(world);
        Assert.Equal(1.3, session.Camera.Scale, 3);
        Assert.InRange(after.X, world.X - 1, world.X + 1);
        Assert.InRange(after.Y, world.Y - 1, world.Y + 1);
    }

    [Fact]
    public void Arrow_keys_stop_at_the_limit()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        for (var i = 0; i < 300; i++)
        {
            session.Key(Direction.Right);
        }

        Assert.Equal(session.Camera, session.Camera.Limit(session.Scene.BoardBounds!.Value, session.Scene.MapArea));
    }

    [Fact]
    public void Drags_and_the_wheel_are_ignored_while_the_desk_is_open()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        session.DeskOpen = true;

        session.BeginDrag(MouseButton.Middle, new Point2(600, 300));
        session.DragTo(new Point2(650, 280));
        session.Wheel(2, new Point2(600, 300));

        Assert.Equal(Camera.Default, session.Camera);
        Assert.False(session.IsDragging);
    }

    [Fact]
    public void Losing_focus_ends_a_drag()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        session.BeginDrag(MouseButton.Middle, new Point2(600, 300));

        session.FocusLost();
        session.DragTo(new Point2(650, 280));

        Assert.False(session.IsDragging);
        Assert.Equal(Camera.Default, session.Camera);
    }

    [Fact]
    public void Us9_sc2_the_scene_under_the_mouse_has_that_objects_label_only()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        session.Key(Direction.Left);
        var tile = Layout.BuildingTile(0);
        var mouse = session.Camera.ToScreen(Layout.Project(tile.X + 1, tile.Y + 1));

        var scene = session.SceneAt(mouse);

        Assert.Equal(session.Scene.WithHover("building:001-alpha").Primitives, scene.Primitives);
        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.Part == "label" && t.Text.StartsWith("001 Alpha", StringComparison.Ordinal));
    }

    [Fact]
    public void D3_no_label_while_dragging_over_the_ticker_outside_the_window_or_with_the_desk_open()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        var tile = Layout.BuildingTile(0);
        var mouse = Layout.Project(tile.X + 1, tile.Y + 1);

        Assert.Equal(session.Scene, session.SceneAt(new Point2(640, SceneBuilder.Height - 10)));
        Assert.Equal(session.Scene, session.SceneAt(new Point2(-5, mouse.Y)));
        session.BeginDrag(MouseButton.Middle, mouse);
        Assert.Equal(session.Scene, session.SceneAt(mouse));
        session.EndDrag();
        session.DeskOpen = true;
        Assert.Equal(session.Scene, session.SceneAt(mouse));
        session.DeskOpen = false;
        Assert.NotEqual(session.Scene, session.SceneAt(mouse));
    }

    private MapSession NewSession() => new(() =>
    {
        reads++;
        return new ColonySnapshot(colony, "");
    });

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
