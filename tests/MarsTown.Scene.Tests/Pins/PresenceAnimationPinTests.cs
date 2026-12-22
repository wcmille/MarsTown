using System.Globalization;

namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins what each presence animation does across the map, so the per-animation branches can move into one table and
/// keep every pixel and text: for each animation name, and for one name no entry knows (the default), a digest per
/// facet. <c>scene</c> is the draw list of a colony with the animation at a building, on a walk, at the farm, at the
/// colony center, in an office and in a house, named and anonymous; <c>hover</c> what the mouse reads over each figure
/// and house; <c>walks</c> whether a walk is still running; <c>atwork</c> whether a row is at work at its place;
/// <c>anontext</c> an anonymous row's hover text; <c>reader</c> whether an anonymous row is read at all.
/// </summary>
public sealed class PresenceAnimationPinTests
{
    private const string Building = "construction-site:004-map-ui-shell";
    private const string At = "2026-12-16T10:05:00Z";

    [Theory]
    [InlineData("sleeping", "anontext:9D5CAFDD397E1661 atwork:E683002CDBED0C98 hover:E2F6B8BCF151B7D5 reader:5FECEB66FFC86F38 scene:80058338CCC43726 walks:033FD8B55FBE7406")]
    [InlineData("walking", "anontext:6741923E8E82E406 atwork:E683002CDBED0C98 hover:7966479CA6F04599 reader:6B86B273FF34FCE1 scene:C1FBCA2C94496D3F walks:8F151F9444778AEB")]
    [InlineData("standing_with_question_mark", "anontext:9D5CAFDD397E1661 atwork:E582C0E1A1180321 hover:183173A712B98A1F reader:6B86B273FF34FCE1 scene:1715C266B5BBDF34 walks:033FD8B55FBE7406")]
    [InlineData("welding", "anontext:9D5CAFDD397E1661 atwork:E582C0E1A1180321 hover:81B35FC84AA59AA7 reader:6B86B273FF34FCE1 scene:D4DC0FCA13A8E816 walks:033FD8B55FBE7406")]
    [InlineData("typing", "anontext:9D5CAFDD397E1661 atwork:E582C0E1A1180321 hover:81B35FC84AA59AA7 reader:6B86B273FF34FCE1 scene:D4DC0FCA13A8E816 walks:033FD8B55FBE7406")]
    public void Each_animation_draws_and_reads_as_before(string animation, string digests)
    {
        var facets = Facets(animation);

        var actual = string.Join(' ', facets.Select(f => f.Key + ":" + BeaconLookPinTests.Digest(f.Value)));

        Assert.True(actual == digests, $"pin {animation}: {actual}\n{string.Join("\n---\n", facets.Select(f => f.Key + "\n" + f.Value))}");
    }

    private static SortedDictionary<string, string> Facets(string animation)
    {
        var view = View(animation);
        var scene = SceneBuilder.Build(view, [], Farm());
        var rows = view.Agents.SelectMany(a => a.Presence).Concat(view.Anonymous).ToList();
        return new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["scene"] = BeaconLookPinTests.Dump(scene.Primitives.Concat(scene.Labels)),
            ["hover"] = string.Join('\n', Probes(scene, view)),
            ["walks"] = string.Join(' ', new[] { "2026-12-16T10:05:00Z", "2026-12-16T10:20:00Z" }.Select(t => PresenceDrawing.WalksAfter(view, DateTimeOffset.Parse(t, CultureInfo.InvariantCulture)))),
            ["atwork"] = string.Join(' ', rows.Select(r => r.IsAtWorkAt(r.Place ?? ""))),
            ["anontext"] = string.Join('\n', view.Anonymous.Select(AnonymousFigures.Text)),
            ["reader"] = ColonyReader.Read(Json(animation)).Anonymous.Count.ToString(CultureInfo.InvariantCulture),
        };
    }

    /// <summary>The hover text at the middle of every polygon of a figure or a house, in draw order.</summary>
    private static IEnumerable<string> Probes(Scene scene, ColonyView view) =>
        scene.Primitives.OfType<PolygonPrimitive>()
            .Where(p => p.Kind is "agent" or "house")
            .Select(p => new Point2((int)p.Points.Average(q => q.X), (int)p.Points.Average(q => q.Y)))
            .Distinct()
            .Select(c => $"{c.X},{c.Y} {Hover.At(scene, view, c) ?? "-"} | {Hover.Chip(scene, view, c) ?? "-"}");

    private static ColonyView View(string a) => ColonyView.Empty with
    {
        PresenceAt = At,
        Features = [new FeatureView("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4)],
        Agents =
        [
            new("Hodor", "house:hodor", null)
            {
                Presence =
                [
                    new PresenceView("s", a, Building, true, new WalkView("farm", Building, "2026-12-16T10:00:00Z", "2026-12-16T10:10:00Z"), "Hodor (a)") { WorktreePath = "C:/w/2", Branch = "a" },
                    new PresenceView("s", a, "farm", false, new WalkView(Building, "farm", "2026-12-16T10:00:00Z", "2026-12-16T10:10:00Z"), "Hodor (b)") { WorktreePath = "C:/w/1", Branch = "b" },
                    new PresenceView("s", a, ColonyCenterDrawing.Place, false, null, "Hodor (c)"),
                ],
            },
            new("Floyd", "house:floyd", null) { Presence = [new PresenceView("s", a, "farm", false, null, null) { WorktreePath = "C:/w/3", Branch = "f" }] },
            new("Picard", "house:picard", null) { Presence = [new PresenceView("s", a, null, false, null, null)] },
            new("Scrooge", "house:scrooge", null)
            {
                WorkplaceTypes = [WorkplaceDrawing.AuditOffice],
                Presence =
                [
                    new PresenceView("s", a, WorkplaceDrawing.AuditOffice, false, null, "Scrooge (a)"),
                    new PresenceView("s", a, Building, false, null, "Scrooge (b)") { WorktreePath = "C:/w/4" },
                ],
            },
            new("Carol", "house:carol", null) { Presence = [new PresenceView("working", "welding", ColonyCenterDrawing.Place, false, null, null)] },
        ],
        Anonymous =
        [
            new PresenceView("s", a, "farm", false, null, null) { Name = "anna", Branch = "x", File = "A.cs" },
            new PresenceView("s", a, Building, true, new WalkView(ColonyCenterDrawing.Place, Building, "2026-12-16T10:00:00Z", "2026-12-16T10:10:00Z"), null) { Branch = "y" },
        ],
    };

    private static FarmLayer Farm() => new("farm", [
        new FarmMark(FarmMarkKind.Pane, [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], new Rgba(46, 125, 50)),
        new FarmMark(FarmMarkKind.Label, [new(0.5, 0.5)], new Rgba(200, 240, 160), "A.cs"),
    ]);

    private static string Json(string animation) =>
        "{ \"model_version\": 1, \"anonymous_presence\": [ { \"state\": \"working\", \"animation\": \"" + animation + "\", \"place\": \"farm\", \"name\": \"anna\" } ] }";
}
