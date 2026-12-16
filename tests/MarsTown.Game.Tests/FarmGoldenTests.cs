using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>Feature 8's farm on the map (008 T016, US1 sc.3, SC-004): one plot per state beside three specs.</summary>
public class FarmGoldenTests
{
    /// <summary>A fixed report: healthy, struggling, broken and not-measured files of different complexity.</summary>
    internal static byte[] Render(FarmState state = FarmState.Fresh)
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
        return SceneImage.Png(SceneBuilder.Build(view, [], FarmLayers.From(farm)));
    }

    [Fact(Skip = "awaiting developer approval of the candidate image in Golden/candidates/farm.png")]
    public void The_farm_with_one_plot_per_state_matches_the_approved_golden() => GoldenTests.CompareWithGolden("farm", Render());

    [Fact]
    public void The_farm_render_is_the_same_twice_and_differs_from_the_map_without_it()
    {
        var first = Render();

        Assert.Equal(first, Render());
        Assert.NotEqual(first, GoldenTests.RenderThroughCommand("three-specs.json"));
    }
}
