using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>Feature 8's farm on the map (008 T016, US1 sc.3, SC-004): one plot per state beside three specs.</summary>
public class FarmGoldenTests
{
    /// <summary>A fixed report: healthy, struggling, broken and not-measured files of different complexity.</summary>
    internal static byte[] Render(FarmState state = FarmState.Fresh) => SceneImage.Png(Build(state));

    internal static Scene.Scene Build(FarmState state = FarmState.Fresh)
    {
        var farm = FarmDeriver.Derive(Report(), state, new PlotRect(0, 0, 400, 400));
        var view = ColonyReader.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json")));
        return SceneBuilder.Build(view, [], FarmLayers.From(farm));
    }

    private static readonly FeatureView Feature = new("001-alpha", 1, "Alpha", "Planned", true, "solid", 3, 5, false, 0.375);

    /// <summary>
    /// 008 T046 (US5): a colony of <paramref name="buildings"/> features with the farm as deep as its building rows, fresh,
    /// stale or empty, and <paramref name="wrights"/> Wrights working at the farm.
    /// </summary>
    internal static Scene.Scene Deep(int buildings, FarmState state = FarmState.Fresh, int wrights = 0)
    {
        var area = Farm.Days.FarmNow.AreaFor(Layout.FarmWidth, Layout.FarmDepth(buildings));
        var farm = FarmDeriver.Derive(state == FarmState.Empty ? null : Report(), state, area);
        var features = Enumerable.Range(1, buildings).Select(i => Feature with { Id = $"{i:000}-f{i}", Number = i, Name = $"Feature {i}" });
        var rows = Enumerable.Range(0, wrights).Select(i => new PresenceView("working", "welding", "farm", false, null, $"Wright ({(char)('a' + i)})") { WorktreePath = $"C:/work/{(char)('a' + i)}" });
        AgentView[] agents = wrights == 0 ? [] : [new AgentView("Wright", "house:wright", null) { WorkplaceTypes = ["farm"], Presence = [.. rows] }];
        var view = ColonyView.Empty with { ModelVersion = 1, Features = [.. features], Agents = agents, PresenceAt = "2026-12-16T10:00:05.000Z" };
        return SceneBuilder.Build(view, [], FarmLayers.From(farm));
    }

    internal static readonly Dictionary<string, Func<byte[]>> DeepImages = new()
    {
        ["farm-five-buildings"] = () => SceneImage.Png(Deep(5)),
        ["farm-nine-buildings"] = () => SceneImage.Png(Deep(9)),
        ["farm-deep-wrights-five"] = () => SceneImage.Png(Deep(5, wrights: 5)),
        ["farm-deep-empty"] = () => SceneImage.Png(Deep(5, FarmState.Empty)),
        ["farm-deep-stale"] = () => SceneImage.Png(Deep(5, FarmState.Stale)),
    };

    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/farm-five-buildings.png")]
    public void The_farm_7_deep_beside_five_buildings_matches_the_approved_golden() => CompareDeep("farm-five-buildings");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/farm-nine-buildings.png")]
    public void The_farm_10_deep_beside_nine_buildings_matches_the_approved_golden() => CompareDeep("farm-nine-buildings");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/farm-deep-wrights-five.png")]
    public void Five_Wrights_on_the_7_deep_farm_match_the_approved_golden() => CompareDeep("farm-deep-wrights-five");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/farm-deep-empty.png")]
    public void The_empty_7_deep_farm_matches_the_approved_golden() => CompareDeep("farm-deep-empty");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/farm-deep-stale.png")]
    public void The_stale_7_deep_farm_matches_the_approved_golden() => CompareDeep("farm-deep-stale");

    private static void CompareDeep(string name) => GoldenTests.CompareWithGolden(name, DeepImages[name]());

    [Fact]
    public void The_deep_farm_renders_repeat_and_differ_from_each_other()
    {
        var renders = DeepImages.ToDictionary(i => i.Key, i => i.Value());

        Assert.All(DeepImages, i => Assert.Equal(renders[i.Key], i.Value()));
        Assert.Equal(renders.Count, renders.Values.Select(Convert.ToBase64String).Distinct().Count());
    }

    private static CodeReport Report() =>
        new(
            new DateTime(2026, 12, 16, 9, 10, 0),
            "abc1234",
            false,
            [
                new ReportFile("src/Colony/ColonyDeriver.cs", 300, 40, 90, 85, 80),
                new ReportFile("src/Store/ColonyStore.cs", 200, 24, 65, 60, 50),
                new ReportFile("src/Scene/SceneBuilder.cs", 250, 30, 30, 25, 20),
                new ReportFile("src/Game/MapWindow.cs", 120, 12, 85, 80, 70),
            ],
            [new NotMeasuredFile("src/Game/PrimitiveRenderer.cs", 16, 90, "GPU code")]);

    [Fact]
    public void The_farm_with_one_plot_per_state_matches_the_approved_golden() => GoldenTests.CompareWithGolden("farm", Render());

    [Fact]
    public void No_farm_text_touches_another_text_or_label_on_the_map() => AssertNoFarmTextTouches(Build());

    [Theory]
    [InlineData(5)]
    [InlineData(9)]
    public void No_farm_text_touches_another_text_on_the_deeper_farm(int buildings) => AssertNoFarmTextTouches(Deep(buildings));

    private static void AssertNoFarmTextTouches(Scene.Scene scene)
    {
        var boxes = scene.Primitives.OfType<TextPrimitive>()
            .Select(t => (t.ObjectId, t.Text, Box: Bounds(t)))
            .ToList();
        var farmTexts = boxes.Where(b => b.ObjectId == "farm").ToList();

        Assert.True(farmTexts.Count >= 6, "the farm draws its title and its plot names");
        for (var i = 0; i < boxes.Count; i++)
        {
            for (var j = i + 1; j < boxes.Count; j++)
            {
                if (boxes[i].ObjectId == "farm" || boxes[j].ObjectId == "farm")
                {
                    Assert.False(Touch(boxes[i].Box, boxes[j].Box), $"'{boxes[i].Text}' touches '{boxes[j].Text}'");
                }
            }
        }
    }

    /// <summary>A text's box, one pixel larger on every side so touching counts.</summary>
    private static (int Left, int Top, int Right, int Bottom) Bounds(TextPrimitive t)
    {
        var (width, height) = BitmapFont.Measure(t.Text, t.Scale);
        return (t.Position.X - 1, t.Position.Y - 1, t.Position.X + width + 1, t.Position.Y + height + 1);
    }

    private static bool Touch((int Left, int Top, int Right, int Bottom) a, (int Left, int Top, int Right, int Bottom) b) =>
        a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

    [Fact]
    public void The_farm_render_is_the_same_twice_and_differs_from_the_map_without_it()
    {
        var first = Render();

        Assert.Equal(first, Render());
        Assert.NotEqual(first, GoldenTests.RenderThroughCommand("three-specs.json"));
    }
}
