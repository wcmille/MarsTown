using MarsTown.Game.Tests.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// Feature 014 T036, T038: the offices, Scrooge at a building and at the audit office, the findings tag, Wrights on farm
/// tiles and the two desk beacons, rendered through <see cref="SceneImage"/> (mockup docs/mockups/2026-12-16/workplaces.png,
/// approved 2026-12-16). Each image is a candidate in Golden/candidates/ until the developer approves it; its test is
/// skipped by name until then. The grayscale checks run now.
/// </summary>
public class WorkplaceGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";
    private const string Site = "construction-site:001-alpha";
    private const string At = "2026-12-16T10:00:05.000Z";

    private static readonly FeatureView Alpha = new("001-alpha", 1, "Alpha", "Planned", true, "solid", 3, 5, false, 0.375);
    private static readonly FeatureView Beta = new("002-beta", 2, "Beta", "Planned", true, "solid", 6, 2, false, 0.75);

    private static readonly FarmLayer Farm = new(null,
    [
        Pane(0, 0, Palette.Done), Pane(0.5, 0, Palette.InProgress), Pane(0, 0.5, Palette.Cutaway), Pane(0.5, 0.5, Palette.Done),
    ]);

    private static FarmMark Pane(double u, double v, Rgba color) =>
        new(FarmMarkKind.Pane, [new UnitPoint(u, v), new UnitPoint(u + 0.5, v), new UnitPoint(u + 0.5, v + 0.5), new UnitPoint(u, v + 0.5)], color);

    private static PresenceView Row(string animation, string? place, bool inside = false, string? path = null, string? label = null, WalkView? walk = null) =>
        new(animation switch { "welding" => "working", "standing_with_question_mark" => "waiting_for_decision", _ => animation }, animation, place, inside, walk, label)
        {
            WorktreePath = path,
        };

    private static AgentView Agent(string name, string[] types, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [.. types], Presence = [.. rows] };

    private static ColonyView View(params AgentView[] agents) => ColonyView.Empty with { ModelVersion = 1, Features = [Alpha, Beta], Agents = agents, PresenceAt = At };

    internal static ColonyView AtWork() => View(
        Agent("Scrooge", ["audit-office"], Row("welding", Site, inside: true)),
        Agent("Xavier", ["review-office"], Row("welding", "review-office")),
        Agent("Wright", ["farm"], Row("welding", "farm", path: "C:/work/a")));

    internal static ColonyView Idle() => View(
        Agent("Scrooge", ["audit-office"], Row("sleeping", null)),
        Agent("Xavier", ["review-office"], Row("sleeping", null)));

    internal static ColonyView Fallback() => View(
        Agent("Scrooge", ["audit-office"], Row("welding", "audit-office")),
        Agent("Xavier", ["review-office"], Row("sleeping", null)));

    internal static ColonyView Findings() => View(
            Agent("Scrooge", ["audit-office"], Row("welding", Site, inside: true)),
            Agent("Xavier", ["review-office"], Row("sleeping", null))) with
    {
        Findings =
        [
            new PlaceFindingsView(Site, [new FindingView("F-12", "Tasks ticked in a Draft spec", true), new FindingView("F-13", "Roadmap order", false), new FindingView("F-14", "Status line", true)]),
            new PlaceFindingsView("audit-office", [new FindingView("F-15", "A finding that names no feature", true)]),
        ],
    };

    internal static ColonyView Wrights(int count) => View(
        Agent("Wright", ["farm"], [.. Enumerable.Range(0, count).Select(i => Row("welding", "farm", path: $"C:/work/{(char)('a' + i)}", label: count > 1 ? $"Wright (fix-{(char)('a' + i)})" : null))]));

    private static byte[] Render(ColonyView view) => SceneImage.Png(SceneBuilder.Build(view, [], Farm));

    internal static readonly Dictionary<string, Func<byte[]>> Images = new()
    {
        ["workplaces-at-work"] = () => Render(AtWork()),
        ["workplaces-idle"] = () => Render(Idle()),
        ["workplaces-fallback"] = () => Render(Fallback()),
        ["workplaces-findings"] = () => Render(Findings()),
        ["wrights-one"] = () => Render(Wrights(1)),
        ["wrights-three"] = () => Render(Wrights(3)),
        ["wrights-five"] = () => Render(Wrights(5)),
        ["desk-xavier-beacon"] = () => SceneImage.Png(DeskPanelTests.Build(DeskBeacons, new Game.Desk.DeskPanelState(OpenKind: "xavier-suggestion"))),
        ["desk-scrooge-beacon"] = () => SceneImage.Png(DeskPanelTests.Build(DeskBeacons, new Game.Desk.DeskPanelState(OpenKind: "scrooge-finding", SelectedRef: "F-12"))),
    };

    internal const string DeskBeacons = """
        {"nothing_waiting":false,"notes":[],"beacons":[
          {"kind":"question","label":"Questions from agents","count":1,"items":[
            {"ref":"7","subject":"Which of A or B for the sync tool?","raised_by":"Hodor","raised_at":"2026-12-16T10:42:00.000Z","deferred":false,"text":"Which of A or B for the sync tool?","note":null}]},
          {"kind":"scrooge-finding","label":"Scrooge: 004 tasks say Planned","count":1,"items":[
            {"ref":"F-12","subject":"004 tasks say Planned","raised_by":"Scrooge","raised_at":"2026-12-16T09:00:00.000Z","deferred":false,"text":"004 tasks say Planned, the status line says Draft","note":null}]},
          {"kind":"xavier-suggestion","label":"Xavier: 2","count":2,"items":[
            {"ref":"S-1","subject":"Give Floyd a shorter report line","raised_by":"Xavier","raised_at":"2026-12-16T09:10:00.000Z","deferred":false,"text":"Give Floyd a shorter report line","note":null},
            {"ref":"S-2","subject":"Merge two near-equal notes files","raised_by":"Xavier","raised_at":"2026-12-16T09:20:00.000Z","deferred":false,"text":"Merge two near-equal notes files","note":null}]}]}
        """;

    [Fact(Skip = Awaiting + "workplaces-at-work.firstrow.png")]
    public void Scrooge_at_a_building_Xavier_at_his_office_and_Wright_at_the_farm_match_the_approved_golden() => Compare("workplaces-at-work");

    [Fact(Skip = GoldenTests.HoverLabels + "workplaces-idle.firstrow.png")]
    public void The_two_offices_with_nobody_at_work_match_the_approved_golden() => Compare("workplaces-idle");

    [Fact(Skip = GoldenTests.HoverLabels + "workplaces-fallback.firstrow.png")]
    public void Scrooge_at_the_audit_office_matches_the_approved_golden() => Compare("workplaces-fallback");

    [Fact(Skip = Awaiting + "workplaces-findings.firstrow.png")]
    public void The_findings_tags_on_a_building_and_the_audit_office_match_the_approved_golden() => Compare("workplaces-findings");

    [Fact(Skip = Awaiting + "wrights-one.firstrow.png")]
    public void One_Wright_on_a_farm_tile_matches_the_approved_golden() => Compare("wrights-one");

    [Fact(Skip = Awaiting + "wrights-three.firstrow.png")]
    public void Three_Wrights_on_three_farm_tiles_match_the_approved_golden() => Compare("wrights-three");

    [Fact(Skip = Awaiting + "wrights-five.firstrow.png")]
    public void Five_Wrights_on_five_farm_tiles_match_the_approved_golden() => Compare("wrights-five");

    [Fact(Skip = Awaiting + "desk-xavier-beacon.png")]
    public void The_Xavier_beacon_and_its_list_match_the_approved_golden() => Compare("desk-xavier-beacon");

    [Fact(Skip = Awaiting + "desk-scrooge-beacon.png")]
    public void The_Scrooge_beacon_and_a_selected_finding_match_the_approved_golden() => Compare("desk-scrooge-beacon");

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact]
    public void The_renders_repeat_and_each_differs_from_the_map_without_the_new_places()
    {
        var plain = Render(View());
        foreach (var (name, render) in Images.Where(i => !i.Key.StartsWith("desk-", StringComparison.Ordinal)))
        {
            var first = render();
            Assert.Equal(first, render());
            Assert.False(plain.AsSpan().SequenceEqual(first), name + " equals the map without the new places");
        }
    }

    [Fact]
    public void Sc004_the_two_offices_differ_in_a_grayscale_render()
    {
        var image = PngTestReader.Decode(Render(Idle()));

        AssertDiffer(GrayCrop(image, Middle("audit-office"), 100, 40), GrayCrop(image, Middle("review-office"), 100, 40), "the audit and review offices");
    }

    [Fact]
    public void Sc004_a_findings_tag_with_a_decision_differs_from_one_without_in_grayscale_at_a_building_and_at_the_audit_office()
    {
        ColonyView With(bool decision) => Findings() with
        {
            Findings =
            [
                new PlaceFindingsView(Site, [new FindingView("F-12", "t", decision)]),
                new PlaceFindingsView("audit-office", [new FindingView("F-12", "t", decision)]),
            ],
        };
        var scene = SceneBuilder.Build(With(true), [], Farm);
        var yes = PngTestReader.Decode(Render(With(true)));
        var no = PngTestReader.Decode(Render(With(false)));
        foreach (var place in new[] { Site, "audit-office" })
        {
            var points = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == "findings:" + place).SelectMany(p => p.Points).ToList();
            var (left, top, right, bottom) = (points.Min(q => q.X), points.Min(q => q.Y), points.Max(q => q.X), points.Max(q => q.Y));
            var center = new Point2((left + right) / 2, (top + bottom) / 2);
            AssertDiffer(GrayCrop(yes, center, right - left, bottom - top), GrayCrop(no, center, right - left, bottom - top), "the tags of " + place);
        }
    }

    [Fact]
    public void Sc004_a_working_walking_and_sleeping_Wright_differ_in_grayscale_at_the_same_spot()
    {
        var walkIn = new WalkView("house:wright", "farm", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:05.000Z");
        var walkOut = new WalkView("house:wright", "farm", "2026-12-16T10:00:05.000Z", "2026-12-16T10:00:15.000Z");
        byte[] One(PresenceView row) => Render(View(Agent("Wright", ["farm"], row)));
        var tile = Layout.FarmFigureTile(0);
        var farmFeet = Layout.Project(tile.X, tile.Y) with { Y = Layout.Project(tile.X, tile.Y).Y + (Layout.TileHeight / 2) };
        var house = Layout.HouseTile(0);
        // 005 US7: a sleeper lies inside the house, so the house case crops the opening (the eaves, 20 pixels up).
        var opening = Layout.Project(house.X, house.Y) with { Y = Layout.Project(house.X, house.Y).Y + (Layout.TileHeight / 2) - 20 };

        AssertDiffer(
            GrayCrop(PngTestReader.Decode(One(Row("welding", "farm", path: "C:/work/a"))), farmFeet with { Y = farmFeet.Y - 18 }, 40, 50),
            GrayCrop(PngTestReader.Decode(One(Row("walking", "farm", path: "C:/work/a", walk: walkIn))), farmFeet with { Y = farmFeet.Y - 18 }, 40, 50),
            "working and walking on the farm tile");
        AssertDiffer(
            GrayCrop(PngTestReader.Decode(One(Row("walking", "farm", path: "C:/work/a", walk: walkOut))), opening, 40, 30),
            GrayCrop(PngTestReader.Decode(One(Row("sleeping", null))), opening, 40, 30),
            "walking out (roof on) and sleeping inside (roof cut away) at the house");
    }

    private static Point2 Middle(string type)
    {
        var tile = Layout.WorkplaceTile(type)!.Value;
        var p = Layout.Project(tile.X + 1, tile.Y + 1);
        return p with { Y = p.Y - 5 };
    }

    /// <summary>The gray levels of a <paramref name="width"/> by <paramref name="height"/> box centered on <paramref name="center"/>.</summary>
    private static int[] GrayCrop(RgbaImage image, Point2 center, int width, int height)
    {
        var gray = new List<int>();
        for (var y = center.Y - (height / 2); y < center.Y + (height / 2); y++)
        {
            for (var x = center.X - (width / 2); x < center.X + (width / 2); x++)
            {
                var (r, g, b, _) = image.Pixel(x, y);
                gray.Add(((r * 299) + (g * 587) + (b * 114)) / 1000);
            }
        }

        return [.. gray];
    }

    private static void AssertDiffer(int[] a, int[] b, string what)
    {
        var differing = a.Zip(b).Count(p => Math.Abs(p.First - p.Second) > 24);
        Assert.True(differing > 40, $"{what} differ in only {differing} gray pixels");
    }
}
