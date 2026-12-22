namespace MarsTown.Scene.Tests.Presence;

/// <summary>017 T015, research R4: the plot an anonymous agent's file stands on.</summary>
public sealed class AnonymousPlotTests
{
    private static FarmMark Pane(string plot, double u0, double u1) =>
        new(FarmMarkKind.Pane, [new(u0, 0), new(u1, 0), new(u1, 1), new(u0, 1)], new Rgba(1, 2, 3)) { Plot = plot };

    private static readonly FarmLayer Farm = new(null, [Pane("src/MarsTown.Scene/TextFit.cs", 0, 0.5), Pane("group:1", 0.5, 1)])
    {
        Members = [new FarmPlotMember("group:1", "src/a/Small.cs")],
    };

    [Theory]
    [InlineData("src/MarsTown.Scene/TextFit.cs", "src/MarsTown.Scene/TextFit.cs")]
    [InlineData("SRC/marstown.scene/textfit.CS", "src/MarsTown.Scene/TextFit.cs")]
    [InlineData("src\\MarsTown.Scene\\TextFit.cs", "src/MarsTown.Scene/TextFit.cs")]
    [InlineData("src/a/Small.cs", "group:1")]
    [InlineData("src\\A\\small.cs", "group:1")]
    public void A_path_finds_its_plot_or_its_group_ignoring_case_and_slash_direction(string file, string plot)
    {
        Assert.Equal(plot, AnonymousPlot.Find(file, Farm));
    }

    [Fact]
    public void No_match_a_null_file_an_empty_farm_and_no_farm_find_nothing()
    {
        Assert.Null(AnonymousPlot.Find("src/New.cs", Farm));
        Assert.Null(AnonymousPlot.Find(null, Farm));
        Assert.Null(AnonymousPlot.Find("src/MarsTown.Scene/TextFit.cs", new FarmLayer("no data", [])));
        Assert.Null(AnonymousPlot.Find("src/MarsTown.Scene/TextFit.cs", null));
    }

    [Fact]
    public void A_stale_farm_finds_nothing()
    {
        Assert.Null(AnonymousPlot.Find("src/MarsTown.Scene/TextFit.cs", Farm with { Stale = true }));
    }

    [Fact]
    public void The_middle_of_a_plot_is_the_middle_of_its_panes_in_the_unit_square()
    {
        Assert.Equal(new UnitPoint(0.25, 0.5), AnonymousPlot.Middle("src/MarsTown.Scene/TextFit.cs", Farm));
        Assert.Equal(new UnitPoint(0.75, 0.5), AnonymousPlot.Middle("group:1", Farm));
        Assert.Null(AnonymousPlot.Middle("nope", Farm));
    }
}
