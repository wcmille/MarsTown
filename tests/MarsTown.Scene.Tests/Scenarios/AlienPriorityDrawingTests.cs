namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 018 T010 (US1, FR-002, FR-003, FR-008, FR-011): an alien is drawn at its priority's size about its feet (high 1.4,
/// low 0.7, medium and unknown 1.0), and an unknown alien's filled body is the one dark green. High, medium and low keep
/// today's colors, a closed alien keeps its dashed outline, and the factors and the green live in one place.
/// </summary>
public class AlienPriorityDrawingTests
{
    private static readonly string[] Priorities = ["high", "medium", "low", "unknown"];

    private static readonly Dictionary<string, (string Part, Rgba Today)> Bodies = new()
    {
        ["open"] = ("alien_open", new Rgba(0x5e, 0xe0, 0x6a)),
        ["wounded"] = ("alien_wounded", new Rgba(0xb6, 0xd8, 0x4a)),
        ["dead"] = ("alien_dead", new Rgba(0x6e, 0x8f, 0x6a)),
        ["closed"] = ("alien_closed", new Rgba(0xe8, 0xee, 0xf6)),
    };

    /// <summary>The proposed dark green of an unknown alien (plan, The look), to be approved on the candidate.</summary>
    private static readonly Rgba DarkGreen = new(0x2a, 0x7f, 0x3a);

    internal static AlienShapeView Shape(string id, string state, int slot, string priority) =>
        AlienSiteTests.Shape(id, state, slot) with { Priority = priority };

    /// <summary>One alien of <paramref name="state"/> and <paramref name="priority"/> alone at slot 5 of site 0.</summary>
    private static Scene Alone(string state, string priority) =>
        SceneBuilder.Build(AlienSiteTests.With(sites: AlienSiteTests.Site(0, "home", 1, Shape("x", state, 5, priority))), []);

    private static PolygonPrimitive Body(Scene scene, string state) =>
        scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "alien:x" && p.Part == Bodies[state].Part);

    private static (int Width, int Height, int Bottom) Size(PolygonPrimitive p) =>
        (p.Points.Max(q => q.X) - p.Points.Min(q => q.X), p.Points.Max(q => q.Y) - p.Points.Min(q => q.Y), p.Points.Max(q => q.Y));

    [Theory]
    [InlineData("open")]
    [InlineData("wounded")]
    [InlineData("dead")]
    [InlineData("closed")]
    public void High_is_1_4_and_low_0_7_times_the_normal_size_and_the_feet_stay_put(string state)
    {
        var normal = Size(Body(Alone(state, "medium"), state));
        var high = Size(Body(Alone(state, "high"), state));
        var low = Size(Body(Alone(state, "low"), state));
        var unknown = Size(Body(Alone(state, "unknown"), state));

        Assert.Equal(normal, unknown);
        Assert.InRange(high.Width / (double)normal.Width, 1.3, 1.5);
        Assert.InRange(high.Height / (double)normal.Height, 1.3, 1.5);
        Assert.InRange(low.Width / (double)normal.Width, 0.6, 0.8);
        Assert.InRange(low.Height / (double)normal.Height, 0.6, 0.8);
        Assert.Equal(normal.Bottom, high.Bottom);
        Assert.Equal(normal.Bottom, low.Bottom);
    }

    [Fact]
    public void Medium_and_unknown_draw_the_same_shapes_as_an_alien_did_before_triage()
    {
        foreach (var state in Bodies.Keys)
        {
            var spot = SceneBuilder.AlienSlotSpot(0, 5);
            var medium = AlienNotByColorAloneTests.Signature(Alone(state, "medium"), "alien:x", spot);

            Assert.Equal(medium, AlienNotByColorAloneTests.Signature(Alone(state, "unknown"), "alien:x", spot));
        }
    }

    [Theory]
    [InlineData("open")]
    [InlineData("wounded")]
    [InlineData("dead")]
    public void An_unknown_filled_body_is_the_one_dark_green_and_the_others_keep_todays_color(string state)
    {
        Assert.Equal(DarkGreen, Body(Alone(state, "unknown"), state).Color);
        foreach (var priority in new[] { "high", "medium", "low" })
        {
            Assert.Equal(Bodies[state].Today, Body(Alone(state, priority), state).Color);
        }
    }

    [Theory]
    [InlineData("high")]
    [InlineData("medium")]
    [InlineData("low")]
    [InlineData("unknown")]
    public void A_closed_alien_keeps_its_dashed_outline_at_every_priority(string priority)
    {
        var body = Body(Alone("closed", priority), "closed");

        Assert.Equal((Fill.Outline, true, Bodies["closed"].Today, Bodies["closed"].Today), (body.Fill, body.Dashed, body.Color, body.OutlineColor));
    }

    [Fact]
    public void Only_unknown_bodies_use_the_dark_green_in_a_scene_of_every_state_and_priority()
    {
        var shapes = Bodies.Keys.SelectMany(state => Priorities.Select(priority => (state, priority))).Take(12)
            .Select((s, i) => Shape($"{s.state}-{s.priority}", s.state, i, s.priority)).ToArray();
        var scene = SceneBuilder.Build(AlienSiteTests.With(sites: AlienSiteTests.Site(0, "at_site", 12, shapes)), []);

        var users = scene.Primitives.Where(p => p switch
        {
            PolygonPrimitive polygon => polygon.Color == DarkGreen || polygon.OutlineColor == DarkGreen,
            LinePrimitive line => line.Color == DarkGreen,
            TextPrimitive text => text.Color == DarkGreen,
            _ => false,
        }).Select(p => (p.ObjectId, p.Part)).ToList();

        Assert.Equal(
            [
                ("alien:open-unknown", "alien_open"), ("alien:open-unknown", "alien_antenna"), ("alien:open-unknown", "alien_antenna"),
                ("alien:wounded-unknown", "alien_wounded"), ("alien:dead-unknown", "alien_dead"),
            ],
            users);
    }

    [Fact]
    public void An_unknown_open_alien_has_dark_green_antennae()
    {
        var antennae = Alone("open", "unknown").Primitives.OfType<LinePrimitive>().Where(l => l.Part == "alien_antenna").ToList();

        Assert.Equal(2, antennae.Count);
        Assert.All(antennae, a => Assert.Equal(DarkGreen, a.Color));
    }

    [Fact]
    public void The_factors_and_the_dark_green_are_written_in_AlienLook_only()
    {
        var folder = Path.Combine(RepoRoot(), "src", "MarsTown.Scene");
        string[] literals = ["1.4", "0.7", "0x2a, 0x7f, 0x3a"];

        var holders = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(f => literals.Where(l => File.ReadAllText(f).Contains(l, StringComparison.OrdinalIgnoreCase)).Select(l => (Path.GetFileName(f), l)))
            .ToList();

        Assert.Equal([("AlienLook.cs", "1.4"), ("AlienLook.cs", "0.7"), ("AlienLook.cs", "0x2a, 0x7f, 0x3a")], holders);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("MarsTown.sln not found above the test folder");
    }
}
