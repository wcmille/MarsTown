namespace MarsTown.Scene.Tests.Presence;

/// <summary>What finding an anonymous agent's plot costs on a large farm, counted in bytes allocated.</summary>
public sealed class AnonymousPlotCostTests
{
    private const int Plots = 1000;

    private static readonly FarmLayer Farm = new(
        null,
        [.. Enumerable.Range(0, Plots).Select(i => new FarmMark(FarmMarkKind.Pane, [new(i, 0), new(i + 1, 0), new(i + 1, 1), new(i, 1)], new Rgba(1, 2, 3)) { Plot = $"src/MarsTown.Scene/File{i}.cs" })])
    {
        Members = [new FarmPlotMember("src/MarsTown.Scene/File0.cs", "src/a/Small.cs")],
    };

    [Fact]
    public void Finding_plots_again_on_the_same_farm_does_not_walk_its_plots_each_time()
    {
        Assert.Equal("src/MarsTown.Scene/File999.cs", AnonymousPlot.Find("SRC\\marstown.scene\\file999.CS", Farm));
        Assert.Equal("src/MarsTown.Scene/File0.cs", AnonymousPlot.Find("src/A/small.cs", Farm));
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 100; i++)
        {
            AnonymousPlot.Find("src/MarsTown.Scene/File999.cs", Farm);
            AnonymousPlot.Find("src/a/Small.cs", Farm);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(allocated < 100_000, $"200 finds on a farm of {Plots} plots allocated {allocated} bytes");
    }
}
