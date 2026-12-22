using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// 009 T032, T033, T054 and T055: the alien attack sites rendered through <see cref="SceneImage"/> (mockup
/// docs/mockups/2026-12-16/aliens.png, approved 2026-12-16). Every image is a candidate in Golden/candidates/ until the
/// developer approves it; its test is skipped by name until then. The grayscale checks run now.
/// </summary>
public class AlienGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";

    private static readonly ColonyView Base = ColonyReader.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json")));

    /// <summary>018 FR-013: every existing alien is unknown and turns dark green, so the seven approved images wait for their triage candidates.</summary>
    private const string Triage = "018: awaiting approval of the triage candidates in Golden/candidates/ (every existing alien is unknown and turns dark green)";

    private static AlienShapeView Shape(string id, string state, int slot, string worktree, bool stale = false, string priority = "unknown") =>
        new(id, state, state switch { "open" => "upright", "wounded" => "tilted", "dead" => "flat", _ => "outline" }, stale, "floyd_report", worktree, "fix", slot, priority);

    private static AlienSiteView Site(int index, string worktree, string floyd, int count, int openWounded, params AlienShapeView[] shapes) =>
        new(index, worktree, "fix", floyd, count, openWounded, shapes.Any(s => s.Stale), [.. shapes]);

    private static AlienShapeView[] Many(int count, string worktree, params string[] states) =>
        [.. Enumerable.Range(0, count).Select(i => Shape($"{worktree[^1]}-{i}", states.Length == 0 ? "open" : states[i % states.Length], i, worktree))];

    /// <summary>A Floyd presence row at the attack site of <paramref name="worktree"/>; working draws him there.</summary>
    private static PresenceView Floyd(string worktree, string branch, string animation = "welding") =>
        new(animation == "welding" ? "working" : animation, animation, "alien-attack-site", false, null, $"Floyd ({branch})") { WorktreePath = worktree, Branch = branch };

    private static ColonyView View(AlienSiteView[] sites, int hidden = 0, params PresenceView[] floyds) =>
        Base with
        {
            Agents = floyds.Length == 0 ? [] : [new AgentView("Floyd", "house:floyd", null) { Presence = [.. floyds] }],
            Alien = new AlienSitesView(sites.Sum(s => s.Count), sites.Sum(s => s.OpenWounded), sites.Any(s => s.Stale), [.. sites], hidden, hidden * 2),
        };

    internal static ColonyView OneSite() => View([Site(0, "C:/work/a", "at_site", 3, 3, Many(3, "C:/work/a"))], 0, Floyd("C:/work/a", "fix-parser"));

    internal static ColonyView ThreeOpen() => View([Site(0, "C:/work/a", "hunting", 3, 3, Many(3, "C:/work/a"))]);

    internal static ColonyView TwelveOfTwenty() => View([Site(0, "C:/work/a", "hunting", 20, 20, Many(12, "C:/work/a"))]);

    internal static ColonyView FiveStates() => View(
        [Site(0, "C:/work/a", "home", 5, 3, Shape("o", "open", 0, "C:/work/a"), Shape("w", "wounded", 1, "C:/work/a"), Shape("d", "dead", 2, "C:/work/a"), Shape("c", "closed", 3, "C:/work/a"), Shape("s", "wounded", 4, "C:/work/a", stale: true))]);

    internal static ColonyView FloydAtRest() => View(
        [Site(0, "C:/work/a", "at_site", 2, 0, Shape("d0", "dead", 0, "C:/work/a"), Shape("d1", "dead", 1, "C:/work/a"))],
        0,
        Floyd("C:/work/a", "fix-parser"));

    internal static ColonyView TwoSites() => View(
        [Site(0, "C:/work/a", "at_site", 3, 3, Many(3, "C:/work/a")), Site(1, "C:/work/b", "at_site", 20, 20, Many(12, "C:/work/b"))],
        0,
        Floyd("C:/work/a", "fix-parser"),
        Floyd("C:/work/b", "fix-ticker"));

    internal static ColonyView ThreeSites() => View(
        [
            Site(0, "C:/work/a", "at_site", 3, 3, Many(3, "C:/work/a")),
            Site(1, "C:/work/b", "at_site", 2, 2, Many(2, "C:/work/b", "open", "wounded")),
            Site(2, "C:/work/c", "at_site", 3, 1, Many(3, "C:/work/c", "open", "dead", "dead")),
        ],
        0,
        Floyd("C:/work/a", "fix-parser"),
        Floyd("C:/work/b", "fix-ticker"),
        Floyd("C:/work/c", "fix-store"));

    private static readonly string[] Priorities = ["high", "medium", "unknown", "low"];

    /// <summary>018: an unknown and a medium alien of each filled state and a closed one, side by side: the dark green against today's greens.</summary>
    internal static ColonyView TriageUnknown() => View(
    [
        Site(0, "C:/work/a", "home", 8, 4,
        [
            .. new[] { "open", "wounded", "dead", "closed" }.Select((s, i) => Shape($"u{i}", s, i, "C:/work/a")),
            .. new[] { "open", "wounded", "dead", "closed" }.Select((s, i) => Shape($"m{i}", s, i + 4, "C:/work/a", priority: "medium")),
        ]),
    ]);

    /// <summary>018: high, medium, unknown and low in each of three rows: open, wounded and dead.</summary>
    internal static ColonyView TriageThreeSizes() => View(
    [
        Site(0, "C:/work/a", "home", 12, 8,
        [
            .. new[] { "open", "wounded", "dead" }.SelectMany((s, row) => Priorities.Select((p, column) => Shape($"{s[0]}{column}", s, (row * 4) + column, "C:/work/a", priority: p))),
        ]),
    ]);

    /// <summary>018 US4 sc.1: twelve aliens of one priority, the four states in turn, Floyd attacking.</summary>
    internal static ColonyView TriageTwelve(string priority) => View(
        [Site(0, "C:/work/a", "at_site", 12, 6, [.. Enumerable.Range(0, 12).Select(i => Shape($"t{i}", new[] { "open", "wounded", "dead", "closed" }[i / 3], i, "C:/work/a", priority: priority))])],
        0,
        Floyd("C:/work/a", "fix-parser"));

    /// <summary>018 US4 sc.2: states in 009's order, priorities mixed inside each, one stale, Floyd attacking.</summary>
    internal static ColonyView TriageMixedStates() => View(
    [
        Site(0, "C:/work/a", "at_site", 10, 5,
            Shape("o0", "open", 0, "C:/work/a", priority: "low"),
            Shape("o1", "open", 1, "C:/work/a", priority: "high"),
            Shape("o2", "open", 2, "C:/work/a"),
            Shape("w0", "wounded", 3, "C:/work/a", priority: "medium"),
            Shape("w1", "wounded", 4, "C:/work/a", stale: true, priority: "high"),
            Shape("d0", "dead", 5, "C:/work/a", priority: "high"),
            Shape("d1", "dead", 6, "C:/work/a"),
            Shape("d2", "dead", 7, "C:/work/a", priority: "low"),
            Shape("c0", "closed", 8, "C:/work/a", priority: "high"),
            Shape("c1", "closed", 9, "C:/work/a", priority: "low")),
    ],
        0,
        Floyd("C:/work/a", "fix-parser"));

    private static byte[] Render(ColonyView view) => SceneImage.Png(SceneBuilder.Build(view, []));

    /// <summary>018 T017: the triage renders, each a candidate in Golden/candidates/ until the developer approves it.</summary>
    internal static readonly Dictionary<string, Func<ColonyView>> TriageScenes = new()
    {
        ["triage-unknown"] = TriageUnknown,
        ["triage-three-sizes"] = TriageThreeSizes,
        ["triage-twelve-high"] = () => TriageTwelve("high"),
        ["triage-twelve-low"] = () => TriageTwelve("low"),
        ["triage-mixed-states"] = TriageMixedStates,
        ["triage-alien-12-of-20"] = TwelveOfTwenty,
        ["triage-alien-3-open"] = ThreeOpen,
        ["triage-alien-five-states"] = FiveStates,
        ["triage-alien-floyd-at-site"] = FloydAtRest,
        ["triage-alien-one-site"] = OneSite,
        ["triage-alien-three-sites"] = ThreeSites,
        ["triage-alien-two-sites"] = TwoSites,
    };

    private static void CompareTriage(string name) => GoldenTests.CompareWithGolden(name, Render(TriageScenes[name]()));

    [Fact(Skip = Triage)]
    public void One_site_three_open_aliens_and_Floyd_attacking_matches_the_approved_golden() => GoldenTests.CompareWithGolden("alien-one-site", Render(OneSite()));

    [Fact(Skip = Triage)]
    public void Us1_sc4_three_open_aliens_match_the_approved_golden() => GoldenTests.CompareWithGolden("alien-3-open", Render(ThreeOpen()));

    [Fact(Skip = Triage)]
    public void Us1_sc5_twelve_shapes_and_the_label_20_match_the_approved_golden() => GoldenTests.CompareWithGolden("alien-12-of-20", Render(TwelveOfTwenty()));

    [Fact(Skip = Triage)]
    public void The_five_states_match_the_approved_golden() => GoldenTests.CompareWithGolden("alien-five-states", Render(FiveStates()));

    [Fact(Skip = Triage)]
    public void Floyd_at_rest_at_his_site_matches_the_approved_golden() => GoldenTests.CompareWithGolden("alien-floyd-at-site", Render(FloydAtRest()));

    [Fact(Skip = Triage)]
    public void Us5_sc2_two_sites_match_the_approved_golden() => GoldenTests.CompareWithGolden("alien-two-sites", Render(TwoSites()));

    [Fact(Skip = Triage)]
    public void Three_sites_as_panel_8_match_the_approved_golden() => GoldenTests.CompareWithGolden("alien-three-sites", Render(ThreeSites()));

    [Fact(Skip = Awaiting)]
    public void Triage_unknown_and_medium_side_by_side_match_the_approved_golden() => CompareTriage("triage-unknown");

    [Fact(Skip = Awaiting)]
    public void Triage_three_sizes_in_three_states_match_the_approved_golden() => CompareTriage("triage-three-sizes");

    [Fact(Skip = Awaiting)]
    public void Triage_twelve_high_aliens_match_the_approved_golden() => CompareTriage("triage-twelve-high");

    [Fact(Skip = Awaiting)]
    public void Triage_twelve_low_aliens_match_the_approved_golden() => CompareTriage("triage-twelve-low");

    [Fact(Skip = Awaiting)]
    public void Triage_mixed_states_and_priorities_match_the_approved_golden() => CompareTriage("triage-mixed-states");

    [Fact(Skip = Awaiting)]
    public void Triage_twelve_of_twenty_matches_the_approved_golden() => CompareTriage("triage-alien-12-of-20");

    [Fact(Skip = Awaiting)]
    public void Triage_three_open_match_the_approved_golden() => CompareTriage("triage-alien-3-open");

    [Fact(Skip = Awaiting)]
    public void Triage_five_states_match_the_approved_golden() => CompareTriage("triage-alien-five-states");

    [Fact(Skip = Awaiting)]
    public void Triage_Floyd_at_rest_matches_the_approved_golden() => CompareTriage("triage-alien-floyd-at-site");

    [Fact(Skip = Awaiting)]
    public void Triage_one_site_matches_the_approved_golden() => CompareTriage("triage-alien-one-site");

    [Fact(Skip = Awaiting)]
    public void Triage_three_sites_match_the_approved_golden() => CompareTriage("triage-alien-three-sites");

    [Fact(Skip = Awaiting)]
    public void Triage_two_sites_match_the_approved_golden() => CompareTriage("triage-alien-two-sites");

    [Fact]
    public void Triage_renders_repeat_byte_for_byte()
    {
        foreach (var (name, scene) in TriageScenes)
        {
            Assert.True(Render(scene()).AsSpan().SequenceEqual(Render(scene())), name + " differs between two renders");
        }
    }

    [Fact]
    public void Us1_sc6_high_normal_and_low_differ_in_a_grayscale_render()
    {
        // 018: one open alien of each size alone at slot 5; the crops differ in gray, so size reads without color.
        var crops = new[] { "high", "medium", "low" }
            .Select(p => GrayCrop(PngTestReader.Decode(Render(View([Site(0, "C:/work/a", "home", 1, 1, Shape("x", "open", 5, "C:/work/a", priority: p))]))), SceneBuilder.AlienSlotSpot(0, 5)))
            .ToList();

        AssertAllDiffer(crops);
    }

    private static readonly string[] States = ["open", "wounded", "dead", "closed"];

    [Fact]
    public void Sc004_open_wounded_dead_and_closed_differ_in_a_grayscale_render()
    {
        // Each state alone at slot 0 of the five-states site, so only the shape differs between the crops.
        var crops = States
            .Select(state => GrayCrop(PngTestReader.Decode(Render(View([Site(0, "C:/work/a", "home", 1, 1, Shape("x", state, 0, "C:/work/a"))]))), SceneBuilder.AlienSlotSpot(0, 0)))
            .ToList();

        AssertAllDiffer(crops);
    }

    [Fact]
    public void Sc004_the_states_differ_in_grayscale_at_every_site_of_the_three_site_render()
    {
        var three = ThreeSites();
        for (var site = 0; site < 3; site++)
        {
            var index = site;
            var crops = States.Select(state =>
            {
                var sites = three.Alien!.Sites.Select(s => s.Index == index ? s with { Shapes = [Shape("x", state, 0, s.Worktree)] } : s).ToArray();
                return GrayCrop(PngTestReader.Decode(Render(three with { Alien = three.Alien with { Sites = [.. sites] } })), SceneBuilder.AlienSlotSpot(index, 0));
            }).ToList();

            AssertAllDiffer(crops);
        }
    }
    [Fact]
    public void The_renders_repeat_and_differ_from_the_map_without_aliens()
    {
        var first = Render(OneSite());

        Assert.Equal(first, Render(OneSite()));
        Assert.NotEqual(Render(Base), first);
    }

    /// <summary>The gray levels of the box around a shape standing at <paramref name="feet"/>: 32 by 40 pixels.</summary>
    private static int[] GrayCrop(RgbaImage image, Point2 feet)
    {
        var gray = new List<int>();
        for (var y = feet.Y - 34; y < feet.Y + 6; y++)
        {
            for (var x = feet.X - 16; x < feet.X + 16; x++)
            {
                var (r, g, b, _) = image.Pixel(x, y);
                gray.Add(((r * 299) + (g * 587) + (b * 114)) / 1000);
            }
        }

        return [.. gray];
    }

    private static void AssertAllDiffer(List<int[]> crops)
    {
        for (var i = 0; i < crops.Count; i++)
        {
            for (var j = i + 1; j < crops.Count; j++)
            {
                var differing = crops[i].Zip(crops[j]).Count(p => Math.Abs(p.First - p.Second) > 24);
                Assert.True(differing > 40, $"shapes {i} and {j} differ in only {differing} gray pixels");
            }
        }
    }
}
