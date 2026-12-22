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

    private sealed class Clock : Store.IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
    }

    private const string Walking = """
        {"model_version":1,"presence_at":"2026-12-16T10:00:00.000Z","features":[],"agents":[{"name":"Hodor","house":"house:hodor","presence":[
          {"state":"walking","animation":"walking","place":"colony-center","walk":{"from":"house:hodor","to":"colony-center",
           "started_at":"2026-12-16T10:00:00.000Z","ends_at":"2026-12-16T10:00:10.000Z"}}]}]}
        """;

    private static Point2 Shadow(Scene.Scene scene)
    {
        var points = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "agent:hodor" && p.Part == "agent_shadow").Points;
        return new Point2((points.Min(p => p.X) + points.Max(p => p.X)) / 2, (points.Min(p => p.Y) + points.Max(p => p.Y)) / 2);
    }

    [Fact]
    public void A_walking_figure_follows_the_clock_between_refreshes_and_ends_on_its_spot()
    {
        var clock = new Clock();
        var session = new MapSession(() => { reads++; return new ColonySnapshot(Walking, "[]"); }, clock);
        session.Update(TimeSpan.Zero, focused: false);
        var start = Shadow(session.Scene);

        clock.UtcNow = clock.UtcNow.AddSeconds(1);
        Assert.False(session.Update(TimeSpan.FromSeconds(1), focused: false));
        var later = Shadow(session.Scene);

        Assert.NotEqual(start, later);
        Assert.Equal(1, reads);

        clock.UtcNow = clock.UtcNow.AddSeconds(20);
        session.Update(TimeSpan.FromSeconds(1.5), focused: false);
        var tile = Layout.ColonyCenterTile;
        Assert.Equal(Layout.Project(tile.X + 1, tile.Y + 1), Shadow(session.Scene));
        var arrived = session.Scene;
        session.Update(TimeSpan.FromSeconds(1.6), focused: false);
        Assert.Same(arrived, session.Scene);
    }

    [Fact]
    public void The_walk_has_as_many_frames_as_the_animation_table_says()
    {
        Assert.Equal(SceneBuilder.WalkFrames, Presence.AnimationTable.Frames(Presence.AnimationId.Walking));
        Assert.Equal(1, Presence.AnimationTable.Frames(Presence.AnimationId.Welding));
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
    public void A_folder_with_a_specs_folder_is_read_and_one_with_a_specs_file_is_not()
    {
        Directory.CreateDirectory(folder);
        var specs = Path.Combine(folder, "specs");
        File.WriteAllText(specs, "");

        var withFile = MapSession.ForFolder(folder, new Clock(), repository: null);
        withFile.Update(TimeSpan.Zero, focused: false);
        Assert.Equal(FolderCheck.NotAProjectFolder, withFile.Scene.Banner);

        File.Delete(specs);
        Directory.CreateDirectory(specs);
        var withFolder = MapSession.ForFolder(folder, new Clock(), repository: null);
        withFolder.Update(TimeSpan.Zero, focused: false);
        Assert.Null(withFolder.View.Refusal);
        Assert.NotEqual(FolderCheck.NotAProjectFolder, withFolder.Scene.Banner);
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
    public void Wheel_without_mouse_is_ignored_while_the_desk_or_menu_is_open()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        session.DeskOpen = true;

        session.Wheel(2);
        Assert.Equal(Camera.Default, session.Camera);

        session.DeskOpen = false;
        session.Menu = new MarsTown.Scene.Menu.MenuState(MarsTown.Scene.Menu.MenuMode.List, [], -1, 0, null, "", null, [], false, false);

        session.Wheel(2);
        Assert.Equal(Camera.Default, session.Camera);
    }

    [Fact]
    public void HoverAt_returns_null_while_dragging_outside_the_map_area_or_with_desk_or_menu_open()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        var tile = Layout.BuildingTile(0);
        var world = Layout.Project(tile.X + 1, tile.Y + 1);
        var over = session.Camera.ToScreen(world);

        Assert.Equal("001 Alpha", session.HoverAt(over));

        session.BeginDrag(MouseButton.Middle, over);
        Assert.Null(session.HoverAt(over));
        session.EndDrag();

        session.DeskOpen = true;
        Assert.Null(session.HoverAt(over));
        session.DeskOpen = false;

        session.Menu = new MarsTown.Scene.Menu.MenuState(MarsTown.Scene.Menu.MenuMode.List, [], -1, 0, null, "", null, [], false, false);
        Assert.Null(session.HoverAt(over));
        session.Menu = null;

        session.BeginDrag(MouseButton.Middle, over);
        session.DragTo(new Point2(over.X, SceneBuilder.Height - 10));
        session.EndDrag();
        var underTicker = session.Camera.ToScreen(world);
        Assert.False(session.Scene.MapArea.Contains(underTicker));
        Assert.Null(session.HoverAt(underTicker));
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

    [Fact]
    public void Us11_sc1_a_resize_rebuilds_the_scene_at_the_new_size_and_keeps_the_center()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        var oldCenter = new Point2(640, (720 - SceneBuilder.TickerStripHeight) / 2);
        var world = session.Camera.ToWorld(oldCenter);

        session.Resize(1920, 1080);
        session.Update(TimeSpan.FromSeconds(0.1), focused: false);

        Assert.Equal(new SceneSize(1920, 1080), session.Size);
        Assert.Equal((1920, 1080), (session.Scene.Width, session.Scene.Height));
        var at = session.Camera.ToScreen(world);
        Assert.InRange(at.X, 959, 961);
        Assert.InRange(at.Y, ((1080 - SceneBuilder.TickerStripHeight) / 2) - 1, ((1080 - SceneBuilder.TickerStripHeight) / 2) + 1);
    }

    [Fact]
    public void A_window_smaller_than_the_minimum_is_held_at_640_by_480_and_a_zero_size_is_ignored()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);

        Assert.Equal(new SceneSize(640, 480), session.Resize(300, 200));
        Assert.Equal(new SceneSize(640, 480), session.Size);
        var camera = session.Camera;
        Assert.Equal(new SceneSize(640, 480), session.Resize(0, 0));
        Assert.Equal(camera, session.Camera);
        Assert.Equal(new SceneSize(640, 480), session.Size);
    }

    [Fact]
    public void Us11_sc6_F11_goes_full_screen_and_back_to_the_windowed_size()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        session.Resize(1000, 700);

        Assert.Equal(new SceneSize(2560, 1440), session.ToggleFullScreen(new SceneSize(2560, 1440)));
        Assert.True(session.FullScreen);
        Assert.Equal(new SceneSize(2560, 1440), session.Size);
        Assert.Equal(new SceneSize(1000, 700), session.ToggleFullScreen(new SceneSize(2560, 1440)));
        Assert.False(session.FullScreen);
        Assert.Equal(new SceneSize(1000, 700), session.Size);
    }

    [Fact]
    public void A_resize_while_full_screen_keeps_the_windowed_size_to_go_back_to()
    {
        var session = NewSession();
        session.Resize(1000, 700);
        session.ToggleFullScreen(new SceneSize(2560, 1440));

        Assert.Equal(new SceneSize(1920, 1080), session.Resize(1920, 1080));

        Assert.Equal(new SceneSize(1000, 700), session.ToggleFullScreen(new SceneSize(2560, 1440)));
    }

    [Fact]
    public void A_session_that_replaces_another_takes_its_size_full_screen_and_windowed_size()
    {
        var old = NewSession();
        old.Resize(1000, 700);
        old.ToggleFullScreen(new SceneSize(2560, 1440));
        var next = NewSession();

        next.TakeWindowFrom(old);
        next.Update(TimeSpan.Zero, focused: false);

        Assert.Equal(new SceneSize(2560, 1440), next.Size);
        Assert.True(next.FullScreen);
        Assert.Equal((2560, 1440), (next.Scene.Width, next.Scene.Height));
        Assert.Equal(Camera.Default.Resize(SceneSize.Default.MapArea, next.Size.MapArea), next.Camera);
        Assert.Equal(new SceneSize(1000, 700), next.ToggleFullScreen(new SceneSize(2560, 1440)));
    }

    [Fact]
    public void The_session_starts_at_1280_by_720()
    {
        Assert.Equal(SceneSize.Default, NewSession().Size);
    }

    private MapSession NewSession() => new(() =>
    {
        reads++;
        return new ColonySnapshot(colony, "");
    });

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
