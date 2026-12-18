using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// 006 T046 (US6, beacons.png, approved by the developer 2026-12-16): the beacons on the map and the list panel over the
/// dimmed map, rendered through <see cref="SceneImage"/>. Each image is a candidate in Golden/candidates/ until the
/// developer approves it; its test is skipped by name until then. They replace the retired desk images (T048).
/// </summary>
public class BeaconGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";

    private static readonly FeatureView Alpha = new("001-alpha", 1, "Alpha", "Planned", true, "solid", 3, 5, false, 0.375);
    private static readonly FeatureView Beta = new("002-beta", 2, "Beta", "Draft", true, "blueprint", 0, 0, true, 0);
    private static readonly FeatureView Gamma = new("003-gamma", 3, "Gamma", "Draft", true, "blueprint", 0, 0, true, 0);

    private static readonly AgentView Scrooge = new("Scrooge", "house:scrooge", null) { WorkplaceTypes = ["audit-office"] };
    private static readonly AgentView Xavier = new("Xavier", "house:xavier", null) { WorkplaceTypes = ["review-office"] };
    private static readonly AgentView Picard = new("Picard", "house:picard", null)
    {
        Presence = [new PresenceView("working", "welding", "colony-center", true, null, null)],
    };

    private static readonly BeaconView[] Waiting =
    [
        new("draft-spec", "data-core", "Draft specs awaiting Planned", 2, 0),
        new("question", "data-core", "Questions from agents", 1, 0),
        new("merge", "data-core", "Branches awaiting a merge decision", 2, 0),
        new("xavier-suggestion", "review-office", "Xavier: 2", 2, 0),
        new("scrooge-finding", "audit-office", "Scrooge: 2", 2, 1),
    ];

    private static ColonyView Map(params AgentView[] agents) => ColonyView.Empty with
    {
        ModelVersion = 1,
        Features = [Alpha, Beta, Gamma],
        Agents = agents,
        Beacons = [.. Waiting],
    };

    private static Scene.Scene Scene(ColonyView view) => SceneBuilder.Build(view);

    /// <summary>The map as the window draws it with the mouse over the Scrooge beacon: its label and its tooltip chip.</summary>
    private static Scene.Scene Hovered()
    {
        var view = Map(Scrooge, Xavier, Picard);
        var scene = Scene(view);
        var shape = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "beacon:scrooge-finding" && p.Part == "beacon");
        var mouse = new Point2(shape.Points.Max(p => p.X) - 6, shape.Points.Max(p => p.Y) - 6);
        var hovered = scene.WithHover(Hover.ObjectAt(scene, mouse));
        return hovered with { Primitives = [.. hovered.Primitives, .. Tooltip.Primitives(Hover.Chip(scene, view, mouse)!, mouse)] };
    }

    /// <summary>The list panel over the dimmed map, as the window draws them in two passes.</summary>
    private static Scene.Scene Panel(string desk, BeaconPanelState state)
    {
        var map = Scene(Map(Scrooge, Xavier, Picard));
        var panel = BeaconPanel.Build(JsonNode.Parse(desk)!, state, SceneSize.Default);
        return map with { Primitives = [.. map.Primitives, .. panel.Primitives] };
    }

    internal static readonly Dictionary<string, Func<byte[]>> Images = new()
    {
        ["beacons-map"] = () => SceneImage.Png(Scene(Map(Scrooge, Xavier, Picard))),
        ["beacons-hover"] = () => SceneImage.Png(Hovered()),
        ["beacons-several"] = () => SceneImage.Png(Scene(Map() with
        {
            Beacons = [new("draft-spec", "data-core", "Draft specs", 2, 0), new("question", "data-core", "Questions", 1, 0), new("merge", "data-core", "Merges", 1, 0), new("carol-list", "data-core", "Carol's list", 128, 0)],
        })),
        ["beacons-fallback"] = () => SceneImage.Png(Scene(Map(Picard))),
        ["beacons-focus"] = () => SceneImage.Png(Beacons.WithFocus(Scene(Map(Scrooge, Xavier, Picard)), "xavier-suggestion")),
        ["panel-scrooge-list"] = () => SceneImage.Png(Panel(BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "scrooge-finding"))),
        ["panel-question-list"] = () => SceneImage.Png(Panel(BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "question", SelectedRef: "7"))),
        ["panel-xavier-list"] = () => SceneImage.Png(Panel(BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "xavier-suggestion"))),
        ["panel-selected"] = () => SceneImage.Png(Panel(BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "merge", SelectedRef: "9"))),
        ["panel-confirmation"] = () => SceneImage.Png(Panel(BeaconPanelTests.Waiting, new BeaconPanelState(
            OpenKind: "draft-spec",
            SelectedRef: "004-map-ui-shell",
            Confirmation: "mark 004-map-ui-shell Planned? Its status line changes to Planned; Picard commits it."))),
        ["panel-empty"] = () => SceneImage.Png(Panel(BeaconPanelTests.Empty, new BeaconPanelState())),
    };

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/beacons-map.png")]
    public void The_beacons_over_the_offices_and_Watneys_data_core_match_the_approved_golden() => Compare("beacons-map");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/beacons-hover.png")]
    public void A_hovered_beacon_with_its_label_and_tooltip_matches_the_approved_golden() => Compare("beacons-hover");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/beacons-several.png")]
    public void Four_kinds_at_the_data_core_and_a_count_of_128_match_the_approved_golden() => Compare("beacons-several");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/beacons-fallback.png")]
    public void Beacons_whose_offices_are_not_drawn_at_the_data_core_match_the_approved_golden() => Compare("beacons-fallback");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/beacons-focus.png")]
    public void A_focused_beacon_with_its_dashed_ring_matches_the_approved_golden() => Compare("beacons-focus");

    [Fact]
    public void The_panel_with_Scrooges_findings_matches_the_approved_golden() => Compare("panel-scrooge-list");

    [Fact]
    public void The_panel_with_a_selected_question_matches_the_approved_golden() => Compare("panel-question-list");

    [Fact]
    public void The_panel_with_Xaviers_suggestions_matches_the_approved_golden() => Compare("panel-xavier-list");

    [Fact]
    public void The_panel_with_a_selected_merge_and_its_buttons_matches_the_approved_golden() => Compare("panel-selected");

    [Fact]
    public void The_panel_with_a_confirmation_matches_the_approved_golden() => Compare("panel-confirmation");

    [Fact]
    public void The_empty_panel_matches_the_approved_golden() => Compare("panel-empty");

    [Fact]
    public void Each_render_repeats_and_differs_from_the_map_with_nothing_waiting()
    {
        var plain = SceneImage.Png(Scene(Map(Scrooge, Xavier, Picard) with { Beacons = [] }));
        foreach (var (name, render) in Images)
        {
            var first = render();
            Assert.Equal(first, render());
            Assert.False(plain.AsSpan().SequenceEqual(first), name + " equals the map with nothing waiting");
        }
    }
}
