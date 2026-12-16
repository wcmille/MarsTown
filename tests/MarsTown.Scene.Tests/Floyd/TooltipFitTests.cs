namespace MarsTown.Scene.Tests.Floyd;

public sealed class TooltipFitTests
{
    [Fact]
    public void A_tooltip_that_fits_on_the_right_of_the_mouse_stays_on_the_right()
    {
        const string Text = "A long name for a building";
        var (width, _) = BitmapFont.Measure(Text, 1);
        var mouse = new Point2(SceneBuilder.Width - 12 - width - 8 - 10, 100);

        var box = Tooltip.Primitives(Text, mouse).OfType<PolygonPrimitive>().Single();

        Assert.True(box.Points.Min(p => p.X) > mouse.X);
        Assert.True(box.Points.Max(p => p.X) <= SceneBuilder.Width);
    }
}
