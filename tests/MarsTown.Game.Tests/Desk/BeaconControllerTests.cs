using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// 006 T042 (US6 sc.2, sc.7 to sc.9, FR-018, FR-020, D2, D5): the map's beacons and the colony center open the list
/// panel; B and Shift+B move the focus, Enter opens, Escape closes; there is no D key. The window forwards clicks and
/// keys to this class with the map scene and camera it draws.
/// </summary>
public sealed class BeaconControllerTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public BeaconControllerTests() => Spec("004-map", "Draft");

    public void Dispose() => repo.Dispose();

    private void Spec(string id, string status)
    {
        var dir = Path.Combine(repo.MainPath, "specs", id);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "spec.md"), $"# Feature Specification: {id}\n\n**Status**: {status}\n");
    }

    private ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    private void Merge(string branch) => Store.Report(new JsonObject
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = "Picard",
        ["kind"] = "decision_request",
        ["detail"] = new JsonObject { ["subject_kind"] = "merge", ["subject"] = branch },
    }.ToJsonString());

    /// <summary>The map as the window shows it: the session's scene on this folder.</summary>
    private MapSession Map()
    {
        var session = MapSession.ForFolder(repo.MainPath, clock);
        session.Update(TimeSpan.Zero, focused: true);
        return session;
    }

    private BeaconController Controller() => BeaconController.ForFolder(repo.MainPath, clock)!;

    internal static Point2 Middle(PolygonPrimitive p) =>
        new((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2);

    private static Point2 BeaconAt(Scene.Scene map, string kind) =>
        Middle(map.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "beacon:" + kind && p.Part == "beacon"));

    internal static Point2 ColonyCenter(Scene.Scene map) =>
        Middle(map.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == "colony-center" && p.Part == "plaza")) with { Y = Middle(map.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == "colony-center" && p.Part == "plaza")).Y + 12 };

    private static Point2 Panel(BeaconController controller, string objectId, string part) =>
        Middle(controller.Panel(SceneSize.Default).Primitives.OfType<PolygonPrimitive>().Last(p => p.ObjectId == objectId && p.Part == part));

    [Fact]
    public void The_game_map_draws_the_beacons_of_the_folder()
    {
        Merge("hodor/004-map");

        Assert.Equal(["draft-spec", "merge"], Beacons.Kinds(Map().Scene));
    }

    [Fact]
    public void A_click_on_a_beacon_opens_the_panel_with_that_kind()
    {
        Merge("hodor/004-map");
        var map = Map();
        var controller = Controller();

        controller.Click(map.Scene, map.Camera, BeaconAt(map.Scene, "merge"), map.Size);

        Assert.True(controller.IsOpen);
        Assert.Equal("merge", controller.State.OpenKind);
    }

    [Fact]
    public void A_click_on_the_colony_center_opens_the_first_kind_that_has_items()
    {
        var map = Map();
        var controller = Controller();

        controller.Click(map.Scene, map.Camera, ColonyCenter(map.Scene), map.Size);

        Assert.True(controller.IsOpen);
        Assert.Contains("Draft specs awaiting Planned (1)", controller.Panel(map.Size).Primitives.OfType<TextPrimitive>().Select(t => t.Text));
    }

    [Fact]
    public void With_nothing_waiting_the_colony_center_still_opens_the_panel_which_says_so()
    {
        Spec("004-map", "Planned (2026-12-16)");
        var map = Map();
        var controller = Controller();

        controller.Click(map.Scene, map.Camera, ColonyCenter(map.Scene), map.Size);

        Assert.True(controller.IsOpen);
        Assert.Contains(DeskTexts.NothingWaiting, controller.Panel(map.Size).Primitives.OfType<TextPrimitive>().Select(t => t.Text));
    }

    [Fact]
    public void A_click_on_empty_ground_opens_nothing()
    {
        var map = Map();
        var controller = Controller();

        controller.Click(map.Scene, map.Camera, new Point2(300, 600), map.Size);

        Assert.False(controller.IsOpen);
    }

    [Fact]
    public void A_click_follows_the_camera()
    {
        Merge("hodor/004-map");
        var map = Map();
        map.Key(Direction.Right);
        var controller = Controller();
        var world = BeaconAt(map.Scene, "merge");

        controller.Click(map.Scene, map.Camera, map.Camera.ToScreen(world), map.Size);

        Assert.Equal("merge", controller.State.OpenKind);
    }

    [Fact]
    public void Escape_the_close_mark_or_a_click_outside_the_panel_closes_it()
    {
        var map = Map();
        var controller = Controller();
        void Open() => controller.Click(map.Scene, map.Camera, ColonyCenter(map.Scene), map.Size);

        Open();
        controller.Key(BeaconKey.Escape, map.Scene);
        Assert.False(controller.IsOpen);

        Open();
        controller.Click(map.Scene, map.Camera, Panel(controller, "panel:close", "close_box"), map.Size);
        Assert.False(controller.IsOpen);

        Open();
        controller.Click(map.Scene, map.Camera, new Point2(5, 5), map.Size);
        Assert.False(controller.IsOpen);
    }

    [Fact]
    public void A_click_on_the_strip_switches_the_kind()
    {
        Merge("hodor/004-map");
        var map = Map();
        var controller = Controller();
        controller.Click(map.Scene, map.Camera, ColonyCenter(map.Scene), map.Size);

        controller.Click(map.Scene, map.Camera, Panel(controller, "strip:merge", "strip_beacon"), map.Size);

        Assert.Equal("merge", controller.State.OpenKind);
    }

    [Fact]
    public void B_and_Shift_B_move_the_focus_Enter_opens_it_and_Escape_closes()
    {
        Merge("hodor/004-map");
        var map = Map().Scene;
        var controller = Controller();

        controller.Key(BeaconKey.Next, map);
        Assert.Equal("draft-spec", controller.Focus);
        controller.Key(BeaconKey.Next, map);
        Assert.Equal("merge", controller.Focus);
        controller.Key(BeaconKey.Next, map);
        Assert.Equal("draft-spec", controller.Focus);
        controller.Key(BeaconKey.Previous, map);
        Assert.Equal("merge", controller.Focus);

        controller.Key(BeaconKey.Enter, map);
        Assert.Equal((true, "merge"), (controller.IsOpen, controller.State.OpenKind));
        controller.Key(BeaconKey.Escape, map);
        Assert.False(controller.IsOpen);
    }

    [Fact]
    public void The_focused_beacon_wears_the_dashed_ring_on_the_map_and_none_while_the_panel_is_open()
    {
        Merge("hodor/004-map");
        var map = Map().Scene;
        var controller = Controller();

        Assert.Equal(map, controller.Map(map));
        controller.Key(BeaconKey.Next, map);
        Assert.Equal("beacon:draft-spec", Assert.Single(controller.Map(map).Primitives, p => p.Part == "beacon_focus").ObjectId);
        controller.Key(BeaconKey.Enter, map);
        Assert.DoesNotContain(controller.Map(map).Primitives, p => p.Part == "beacon_focus");
    }

    [Theory]
    [InlineData(Keys.B, false, BeaconKey.Next)]
    [InlineData(Keys.B, true, BeaconKey.Previous)]
    [InlineData(Keys.Enter, false, BeaconKey.Enter)]
    [InlineData(Keys.Escape, false, BeaconKey.Escape)]
    public void The_keys_are_B_Shift_B_Enter_and_Escape(Keys key, bool shift, BeaconKey expected)
    {
        Assert.Equal(expected, BeaconController.KeyFor(key, shift));
    }

    [Fact]
    public void There_is_no_D_key()
    {
        Assert.Null(BeaconController.KeyFor(Keys.D, shift: false));
    }

    [Fact]
    public void An_open_panel_reads_new_items_every_two_seconds()
    {
        var map = Map();
        var controller = Controller();
        controller.Click(map.Scene, map.Camera, ColonyCenter(map.Scene), map.Size);
        controller.Update(TimeSpan.Zero);
        Merge("hodor/005-presence");

        controller.Update(TimeSpan.FromSeconds(1.9));
        Assert.DoesNotContain(controller.Panel(map.Size).Primitives, p => p.ObjectId == "strip:merge");
        controller.Update(TimeSpan.FromSeconds(2));
        Assert.Contains(controller.Panel(map.Size).Primitives, p => p.ObjectId == "strip:merge");
    }

    [Fact]
    public void A_folder_that_is_not_a_project_has_no_beacon_controller()
    {
        Assert.Null(BeaconController.ForFolder(repo.OutsidePath, clock));
    }

    [Fact]
    public void The_first_update_after_opening_does_not_read_a_second_time()
    {
        var reads = 0;
        var map = Map();
        var controller = new BeaconController(() => { reads++; return new JsonObject(); }, actions: null);
        controller.Click(map.Scene, map.Camera, ColonyCenter(map.Scene), map.Size);

        controller.Update(TimeSpan.FromSeconds(10));

        Assert.Equal(1, reads);
    }

    [Fact]
    public void A_degenerate_colony_center_polygon_does_not_match_clicks()
    {
        var degenerate = new Scene.Scene(
            100,
            100,
            new EquatableArray<Primitive>(
            [
                new PolygonPrimitive(
                    "colony-center",
                    "colony-center",
                    "plaza",
                    new EquatableArray<Point2>([new Point2(0, 0)]),
                    Fill.Solid,
                    new Rgba(0, 0, 0),
                    new Rgba(0, 0, 0),
                    Dashed: false),
            ]),
            null);
        var controller = new BeaconController(() => new JsonObject(), actions: null);

        controller.Click(degenerate, Camera.Default, new Point2(50, 50), SceneSize.Default);

        Assert.False(controller.IsOpen);
    }
}

/// <summary>006 T042: every T032 pin runs against the beacon controller, opened from the map.</summary>
public sealed class BeaconControllerPins : PanelBehaviorPins
{
    protected override IPanelDriver Driver() => new BeaconDriver(BeaconController.ForFolder(Folder, Clock)!, () =>
    {
        var map = MapSession.ForFolder(Folder, Clock);
        map.Update(TimeSpan.Zero, focused: true);
        return map;
    });

    private sealed class BeaconDriver(BeaconController controller, Func<MapSession> map) : IPanelDriver
    {
        private Scene.Scene PanelScene => controller.Panel(SceneSize.Default);

        public string? Confirmation => controller.State.Confirmation;

        public IReadOnlyList<string> Texts => [.. PanelScene.Primitives.OfType<TextPrimitive>().Select(t => t.Text)];

        public IReadOnlyList<string> Buttons =>
            [.. PanelScene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "item_button_box").Select(p => p.ObjectId["action:".Length..])];

        public void OpenFirst()
        {
            var session = map();
            controller.Close();
            controller.Click(session.Scene, session.Camera, BeaconControllerTests.ColonyCenter(session.Scene), session.Size);
        }

        public void Open(string kind)
        {
            var session = map();
            controller.Close();
            var beacon = session.Scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "beacon:" + kind && p.Part == "beacon");
            controller.Click(session.Scene, session.Camera, BeaconControllerTests.Middle(beacon), session.Size);
        }

        public void Select(string itemRef) => Click($"item:{itemRef}", "item_box");

        public void Press(string verb, string itemRef) => Click($"action:{verb}:{itemRef}", "item_button_box");

        public void Confirm() => Click("dialog:confirm", "dialog_button_box");

        public void Cancel() => Click("dialog:cancel", "dialog_button_box");

        private void Click(string objectId, string part)
        {
            var polygon = PanelScene.Primitives.OfType<PolygonPrimitive>().Last(p => p.ObjectId == objectId && p.Part == part);
            controller.Click(map().Scene, Camera.Default, BeaconControllerTests.Middle(polygon), SceneSize.Default);
        }
    }
}
