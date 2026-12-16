namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Task T031: the ticker strip at the bottom of the map; the source is a word, not a color (FR-011, FR-016).</summary>
public class Us5TickerStripTests
{
    private static readonly TickerLine[] SixLines =
    [
        new("Hodor", "1", "Hodor started work on feature 004", false),
        new("commander", "2", "commander changed a spec status on feature 005", false),
        new("Watney", "3", "Watney declined: mark spec 004 Planned, asked by Hodor", false),
        new("Floyd", "4", "Floyd found a bug on feature 002", false),
        new("Watney", "5", "Sol 12.", true),
        new("Carol", "6", "Carol finished work", false),
    ];

    [Fact]
    public void The_newest_lines_are_drawn_oldest_first_each_with_its_source_word()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty, SixLines);
        var texts = scene.Primitives.OfType<TextPrimitive>().Where(t => t.Kind == "ticker").ToList();

        Assert.Equal(
            ["Watney declined: mark spec 004 Planned, asked by Hodor", "Floyd found a bug on feature 002", "Sol 12.", "Carol finished work"],
            texts.Where(t => t.Part == "ticker_text").Select(t => t.Text));
        Assert.Equal(["WATNEY", "FLOYD", "WATNEY", "CAROL"], texts.Where(t => t.Part == "ticker_source").Select(t => t.Text));
        Assert.True(texts.Where(t => t.Part == "ticker_text").Select(t => t.Position.Y).SequenceEqual(texts.Where(t => t.Part == "ticker_text").Select(t => t.Position.Y).Order()));
    }

    [Fact]
    public void The_strip_lies_along_the_bottom_edge_and_is_drawn_last()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty, SixLines);
        var strip = Assert.Single(scene.Primitives.OfType<PolygonPrimitive>(), p => p.Part == "ticker_strip");

        Assert.Equal(SceneBuilder.Height, strip.Points.Max(p => p.Y));
        Assert.Equal("ticker", scene.Primitives[^1].Kind);
    }

    [Fact]
    public void Without_lines_there_is_no_strip()
    {
        Assert.DoesNotContain(SceneBuilder.Build(ColonyView.Empty with { Features = [new("a", 1, "A", null, true, null, 0, 0, true, 0)] }, []).Primitives, p => p.Kind == "ticker");
    }

    [Fact]
    public void Building_from_a_view_alone_shows_the_view_lines_from_Watney()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty);

        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.Part == "ticker_text" && t.Text == SceneBuilder.EmptyColonyBanner);
    }
}
