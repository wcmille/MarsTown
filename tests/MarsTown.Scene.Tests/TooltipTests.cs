namespace MarsTown.Scene.Tests;

/// <summary>The hover tooltip: the full name in a label box beside the mouse, kept on the screen.</summary>
public class TooltipTests
{
    [Fact]
    public void The_tooltip_shows_the_text_beside_the_mouse()
    {
        var items = Tooltip.Primitives("004 Map, UI Shell and Watney's Data Core", new Point2(100, 100));

        var text = Assert.Single(items.OfType<TextPrimitive>());
        Assert.Equal("004 Map, UI Shell and Watney's Data Core", text.Text);
        Assert.True(text.Position.X > 100 && text.Position.Y > 100);
        Assert.All(items, p => Assert.Equal("tooltip", p.Kind));
    }

    [Fact]
    public void Near_the_right_edge_the_tooltip_opens_to_the_left()
    {
        var box = Tooltip.Primitives("A long name for a building", new Point2(SceneBuilder.Width - 5, 100)).OfType<PolygonPrimitive>().Single();

        Assert.True(box.Points.Max(p => p.X) <= SceneBuilder.Width);
    }
}
