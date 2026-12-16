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
        var report = new CodeReport(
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
        var farm = FarmDeriver.Derive(report, state, new PlotRect(0, 0, 400, 400));
        var view = ColonyReader.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json")));
        return SceneBuilder.Build(view, [], FarmLayers.From(farm));
    }

    [Fact(Skip = "awaiting developer approval of the candidate image in Golden/candidates/farm.hover.png")]
    public void The_farm_with_one_plot_per_state_matches_the_approved_golden() => GoldenTests.CompareWithGolden("farm", Render());

    [Fact]
    public void No_farm_text_touches_another_text_or_label_on_the_map()
    {
        var boxes = Build().Primitives.OfType<TextPrimitive>()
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
