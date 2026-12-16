namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 006 T036 (US6 sc.1, sc.4, sc.6, FR-015 to FR-017, beacons.png panels 1, 3b, 6): one beacon per kind with items,
/// floating over its place (the review office, the audit office, Watney's data core), the exact count inside, in
/// registration order 42 px apart; a place that is not drawn sends its beacon to the data core.
/// </summary>
public sealed class BeaconLayerTests
{
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    internal static readonly AgentView Scrooge = new("Scrooge", "house:scrooge", null) { WorkplaceTypes = ["audit-office"] };
    internal static readonly AgentView Xavier = new("Xavier", "house:xavier", null) { WorkplaceTypes = ["review-office"] };

    internal static BeaconView B(string kind, int count, string place = "data-core", int needsDecision = 0) => new(kind, place, kind, count, needsDecision);

    /// <summary>The fixture of US6: two Draft specs, a question, a merge decision, two suggestions and three findings.</summary>
    internal static ColonyView Fixture(params AgentView[] agents) => ColonyView.Empty with
    {
        Features = [A],
        Agents = agents.Length == 0 ? [Scrooge, Xavier] : agents,
        Beacons =
        [
            B("draft-spec", 2),
            B("question", 1),
            B("merge", 1),
            B("xavier-suggestion", 2, "review-office"),
            B("scrooge-finding", 3, "audit-office", 1),
        ],
    };

    private static List<PolygonPrimitive> Shapes(Scene scene) =>
        [.. scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Kind == "beacon" && p.Part == "beacon")];

    private static PolygonPrimitive Shape(Scene scene, string kind) => Shapes(scene).Single(p => p.ObjectId == "beacon:" + kind);

    private static Point2 Center(PolygonPrimitive p) =>
        new((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2);

    private static string Count(Scene scene, string kind) =>
        scene.Primitives.OfType<TextPrimitive>().Single(t => t.ObjectId == "beacon:" + kind && t.Part == "beacon_count").Text;

    [Fact]
    public void The_reader_learns_kind_place_label_count_and_the_findings_that_need_a_decision()
    {
        var view = ColonyReader.Read("""
            {"model_version":1,"desk":{"nothing_waiting":false,"notes":[],"beacons":[
              {"kind":"scrooge-finding","place":"audit-office","label":"Scrooge: 2","count":2,"items":[{"ref":"F-1","note":"needs a decision"},{"ref":"F-2","note":null}]},
              {"kind":"question","label":"Questions from agents","count":1,"items":[]},
              {"kind":"broken","place":"data-core"},
              {"kind":"carol-list","label":"Carol's list","count":1,"items":[],"place":"colony-center"}]}}
            """);

        Assert.Equal(
            [
                new BeaconView("scrooge-finding", "audit-office", "Scrooge: 2", 2, 1),
                new BeaconView("question", "data-core", "Questions from agents", 1, 0),
                new BeaconView("carol-list", "colony-center", "Carol's list", 1, 0),
            ],
            view.Beacons);
    }

    [Fact]
    public void Each_kind_with_items_floats_over_its_place_with_its_exact_count()
    {
        var scene = SceneBuilder.Build(Fixture());

        Assert.Equal(["draft-spec", "question", "merge", "xavier-suggestion", "scrooge-finding"], Shapes(scene).Select(p => p.ObjectId["beacon:".Length..]));
        Assert.Equal(["2", "1", "1", "2", "3"], new[] { "draft-spec", "question", "merge", "xavier-suggestion", "scrooge-finding" }.Select(k => Count(scene, k)));

        var review = Layout.WorkplaceTile("review-office")!.Value;
        var audit = Layout.WorkplaceTile("audit-office")!.Value;
        Assert.Equal(Layout.Project(review.X + 1, review.Y + 1).X, Center(Shape(scene, "xavier-suggestion")).X);
        Assert.Equal(Layout.Project(audit.X + 1, audit.Y + 1).X, Center(Shape(scene, "scrooge-finding")).X);
        Assert.True(Center(Shape(scene, "scrooge-finding")).Y < Layout.Project(audit.X, audit.Y).Y - 36, "the beacon floats above the office's roof");
    }

    [Fact]
    public void Several_kinds_at_one_place_stand_in_registration_order_42_px_apart()
    {
        var scene = SceneBuilder.Build(Fixture());

        var xs = new[] { "draft-spec", "question", "merge" }.Select(k => Center(Shape(scene, k))).ToList();
        Assert.Equal([42, 42], xs.Zip(xs.Skip(1), (a, b) => b.X - a.X));
        Assert.Single(xs.Select(p => p.Y).Distinct());
    }

    [Fact]
    public void Beacons_at_one_office_are_centered_over_it()
    {
        var view = Fixture() with { Beacons = [B("a", 1, "audit-office"), B("b", 1, "audit-office")] };

        var scene = SceneBuilder.Build(view);

        var audit = Layout.WorkplaceTile("audit-office")!.Value;
        var middle = (Center(Shape(scene, "a")).X + Center(Shape(scene, "b")).X) / 2;
        Assert.Equal(Layout.Project(audit.X + 1, audit.Y + 1).X, middle);
    }

    [Fact]
    public void A_kind_with_no_items_draws_nothing_and_with_nothing_waiting_the_scene_is_todays()
    {
        var today = SceneBuilder.Build(Fixture() with { Beacons = [] });

        Assert.Equal(today.Primitives, SceneBuilder.Build(Fixture() with { Beacons = [B("question", 0)] }).Primitives);
        Assert.Equal(today.Labels, SceneBuilder.Build(Fixture() with { Beacons = [B("question", 0)] }).Labels);
        Assert.DoesNotContain(today.Primitives, p => p.Kind == "beacon");
    }

    [Fact]
    public void A_beacon_whose_place_is_not_drawn_floats_with_the_data_core_beacons()
    {
        var scene = SceneBuilder.Build(Fixture(new AgentView("Hodor", "house:hodor", null)));

        var row = new[] { "draft-spec", "question", "merge", "xavier-suggestion", "scrooge-finding" }.Select(k => Center(Shape(scene, k))).ToList();
        Assert.True(row.Max(p => p.Y) - row.Min(p => p.Y) <= 2, "one row (a pentagon's box sits 2 px higher)");
        Assert.Equal([42, 42, 42, 42], row.Zip(row.Skip(1), (a, b) => b.X - a.X));
    }

    [Fact]
    public void An_unknown_place_also_falls_back_to_the_data_core()
    {
        var scene = SceneBuilder.Build(Fixture() with { Beacons = [B("question", 1), B("mystery", 4, "moon-base")] });

        Assert.Equal(42, Center(Shape(scene, "mystery")).X - Center(Shape(scene, "question")).X);
    }

    [Fact]
    public void Three_digit_counts_widen_the_shape_and_are_never_capped()
    {
        var one = Shape(SceneBuilder.Build(Fixture() with { Beacons = [B("question", 1)] }), "question");
        var many = SceneBuilder.Build(Fixture() with { Beacons = [B("question", 128)] });

        Assert.Equal("128", Count(many, "question"));
        Assert.True(Shape(many, "question").Points.Max(p => p.X) - Shape(many, "question").Points.Min(p => p.X) > one.Points.Max(p => p.X) - one.Points.Min(p => p.X));
    }

    [Fact]
    public void Each_kind_has_its_own_shape()
    {
        var scene = SceneBuilder.Build(Fixture() with { Beacons = [B("draft-spec", 1), B("question", 1), B("merge", 1), B("scrooge-finding", 1), B("xavier-suggestion", 1), B("carol-list", 1)] });

        Assert.Equal([4, 16, 6, 3, 5, 4], new[] { "draft-spec", "question", "merge", "scrooge-finding", "xavier-suggestion", "carol-list" }.Select(k => Shape(scene, k).Points.Count));
        Assert.NotEqual(Shape(scene, "draft-spec").Points.Select(p => p.X - Center(Shape(scene, "draft-spec")).X), Shape(scene, "carol-list").Points.Select(p => p.X - Center(Shape(scene, "carol-list")).X));
    }

    [Fact]
    public void Beacons_are_drawn_after_buildings_figures_and_labels_but_before_the_ticker()
    {
        var view = Fixture() with { Agents = [Scrooge, Xavier, new AgentView("Hodor", "house:hodor", "construction-site:004-map-ui-shell")] };

        var scene = SceneBuilder.Build(view, [new TickerLine("Hodor", "t", "built", false)]);

        var list = scene.Primitives.ToList();
        var firstBeacon = list.FindIndex(p => p.Kind == "beacon");
        Assert.True(list.FindLastIndex(p => p.Kind is "building" or "agent" or "workplace" or "house" or "data-core" or "colony-center") < firstBeacon);
        Assert.True(list.FindIndex(p => p.Kind == "ticker") > list.FindLastIndex(p => p.Kind == "beacon"));
    }

    [Fact]
    public void A_beacon_has_a_dotted_stem_down_to_its_place_and_its_name_only_on_hover()
    {
        var scene = SceneBuilder.Build(Fixture());

        Assert.Contains(scene.Primitives.OfType<LinePrimitive>(), l => l.ObjectId == "beacon:scrooge-finding" && l.Part == "beacon_stem" && l.Dashed);
        Assert.DoesNotContain(scene.Primitives.OfType<TextPrimitive>(), t => t.Kind == "beacon" && t.Part == "label");
        Assert.Contains(scene.WithHover("beacon:scrooge-finding").Primitives.OfType<TextPrimitive>(), t => t.Part == "label" && t.Text == "Scrooge findings");
    }

    [Fact]
    public void The_scene_is_a_pure_function_of_its_input()
    {
        Assert.Equal(SceneBuilder.Build(Fixture()), SceneBuilder.Build(Fixture()));
    }

    [Fact]
    public void A_beacon_stays_clear_of_the_colony_center_walls_and_the_data_core_label()
    {
        var view = Fixture() with { Beacons = [B("draft-spec", 2), B("question", 1), B("merge", 1), B("carol-list", 128), B("xavier-suggestion", 2, "review-office"), B("scrooge-finding", 3, "audit-office")] };
        var scene = SceneBuilder.Build(view);

        var walls = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Kind == "colony-center" && p.Part is "back_wall" or "roof").ToList();
        var coreLabel = scene.Labels.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "data-core" && p.Part == "label_box");
        foreach (var beacon in Shapes(scene))
        {
            Assert.False(Overlap(beacon, coreLabel), beacon.ObjectId + " overlaps the data core's label");
            Assert.All(walls, w => Assert.False(Overlap(beacon, w), beacon.ObjectId + " overlaps the colony center"));
            Assert.True(beacon.Points.Min(p => p.Y) >= 0, beacon.ObjectId + " is above the top of the map");
        }
    }

    private static bool Overlap(PolygonPrimitive a, PolygonPrimitive b) =>
        a.Points.Min(p => p.X) < b.Points.Max(p => p.X) && b.Points.Min(p => p.X) < a.Points.Max(p => p.X)
        && a.Points.Min(p => p.Y) < b.Points.Max(p => p.Y) && b.Points.Min(p => p.Y) < a.Points.Max(p => p.Y);
}
