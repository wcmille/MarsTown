using System.Text.Json.Nodes;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Game.Desk;
using MarsTown.Scene;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// Pins what a click on the open list panel does with each target before the targets get one owner: an item toggles
/// its selection, an empty spot inside the box does nothing, and while a confirmation is pending only Confirm and
/// Cancel act; every other click, inside or outside the panel, leaves the question, the list and the selection.
/// </summary>
public sealed class PanelClickPinTests : IDisposable
{
    private static readonly Scene.Scene Map = new(
        SceneBuilder.Width,
        SceneBuilder.Height,
        [new PolygonPrimitive("colony-center", "colony-center", "plaza", [new(10, 10), new(50, 10), new(50, 40), new(10, 40)], Fill.Solid, Palette.Plaza, Palette.Edge, false)],
        null);

    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public void Dispose() => repo.Dispose();

    private static BeaconController OpenOn(string desk)
    {
        var controller = new BeaconController(() => JsonNode.Parse(desk)!, actions: null);
        controller.Click(Map, Camera.Default, new Point2(30, 25), SceneSize.Default);
        return controller;
    }

    private static PolygonPrimitive Target(BeaconController controller, string objectId, string part) =>
        controller.Panel(SceneSize.Default).Primitives.OfType<PolygonPrimitive>().Last(p => p.ObjectId == objectId && p.Part == part);

    private static void ClickOn(BeaconController controller, PolygonPrimitive target) =>
        controller.Click(Map, Camera.Default, BeaconControllerTests.Middle(target), SceneSize.Default);

    private static void ClickAt(BeaconController controller, Point2 screen) => controller.Click(Map, Camera.Default, screen, SceneSize.Default);

    [Fact]
    public void A_click_on_an_item_selects_it_and_a_second_click_clears_the_selection()
    {
        var controller = OpenOn(BeaconPanelTests.Waiting);

        ClickOn(controller, Target(controller, "item:004-map-ui-shell", "item_box"));
        Assert.Equal("004-map-ui-shell", controller.State.SelectedRef);
        ClickOn(controller, Target(controller, "item:006-colony-center-desk", "item_box"));
        Assert.Equal("006-colony-center-desk", controller.State.SelectedRef);
        ClickOn(controller, Target(controller, "item:006-colony-center-desk", "item_box"));
        Assert.Null(controller.State.SelectedRef);
    }

    [Fact]
    public void A_click_on_the_strip_opens_that_kind_and_clears_the_selection()
    {
        var controller = OpenOn(BeaconPanelTests.Waiting);
        ClickOn(controller, Target(controller, "item:004-map-ui-shell", "item_box"));

        ClickOn(controller, Target(controller, "strip:question", "strip_beacon"));

        Assert.Equal(new BeaconPanelState(OpenKind: "question"), controller.State);
    }

    [Fact]
    public void A_click_inside_the_box_on_no_target_leaves_the_panel_as_it_was()
    {
        var controller = OpenOn(BeaconPanelTests.Waiting);
        ClickOn(controller, Target(controller, "item:004-map-ui-shell", "item_box"));
        var box = BeaconPanel.Box(SceneSize.Default);

        ClickAt(controller, new Point2(box.Left + 3, box.Bottom - 3));

        Assert.True(controller.IsOpen);
        Assert.Equal(new BeaconPanelState(SelectedRef: "004-map-ui-shell"), controller.State);
    }

    [Fact]
    public void The_buttons_are_the_actions_of_the_kinds_handed_to_the_controller()
    {
        var registry = new BeaconRegistry();
        registry.Register(new PokeKind());
        var controller = new BeaconController(() => JsonNode.Parse(BeaconPanelTests.Waiting)!, actions: null, new BeaconKinds(registry));
        controller.Click(Map, Camera.Default, new Point2(30, 25), SceneSize.Default);
        ClickOn(controller, Target(controller, "strip:question", "strip_beacon"));

        ClickOn(controller, Target(controller, "item:7", "item_box"));

        Assert.Equal(["action:poke:7"], controller.Panel(SceneSize.Default).Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "item_button_box").Select(p => p.ObjectId));
    }

    [Fact]
    public void A_click_on_a_button_without_desk_actions_does_nothing()
    {
        var controller = OpenOn(BeaconPanelTests.Waiting);
        ClickOn(controller, Target(controller, "strip:merge", "strip_beacon"));
        ClickOn(controller, Target(controller, "item:9", "item_box"));

        ClickOn(controller, Target(controller, "action:approve:9", "item_button_box"));

        Assert.True(controller.IsOpen);
        Assert.Equal(new BeaconPanelState(OpenKind: "merge", SelectedRef: "9"), controller.State);
    }

    [Fact]
    public void While_a_confirmation_is_pending_only_Confirm_and_Cancel_act()
    {
        var spec = Path.Combine(repo.MainPath, "specs", "001-a");
        Directory.CreateDirectory(spec);
        File.WriteAllText(Path.Combine(spec, "spec.md"), "# Feature Specification: 001-a\n\n**Status**: Draft\n");
        var controller = BeaconController.ForFolder(repo.MainPath, clock)!;
        ClickAt(controller, new Point2(30, 25));
        ClickOn(controller, Target(controller, "item:001-a", "item_box"));
        ClickOn(controller, Target(controller, "action:mark-planned:001-a", "item_button_box"));
        var pending = controller.State;
        Assert.NotNull(pending.Confirmation);

        ClickOn(controller, Target(controller, "panel:close", "close_box"));
        ClickOn(controller, Target(controller, "item:001-a", "item_box"));
        ClickOn(controller, Target(controller, "dialog", "dialog_box"));
        ClickAt(controller, new Point2(2, 2));
        Assert.True(controller.IsOpen);
        Assert.Equal(pending, controller.State);

        ClickOn(controller, Target(controller, "dialog:cancel", "dialog_button_box"));
        Assert.Equal(pending with { Confirmation = null }, controller.State);

        ClickOn(controller, Target(controller, "action:mark-planned:001-a", "item_button_box"));
        ClickOn(controller, Target(controller, "dialog:confirm", "dialog_button_box"));
        Assert.Equal(new BeaconPanelState(), controller.State);
        Assert.Contains("**Status**: Planned", File.ReadAllText(Path.Combine(spec, "spec.md")), StringComparison.Ordinal);
    }

    /// <summary>A kind whose only action is a poke, to show the panel asks the kinds it was given.</summary>
    private sealed class PokeKind : IBeaconKind
    {
        public string Name => "question";

        public string Label => "Pokes";

        public IReadOnlyList<BeaconAction> Actions => [new("poke", "Poke", (_, _, _, _) => throw new InvalidOperationException())];

        public IReadOnlyList<BeaconItem> List(DeskContext context) => [];
    }
}
