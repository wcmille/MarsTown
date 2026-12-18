using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>004 FR-032: the two rotate buttons, lower right above the ticker.</summary>
public class RotateButtonTests
{
    private static Scene Build(SceneSize size, bool buttons) =>
        SceneBuilder.Build(ColonyView.Empty, [], null, EmptySpriteSet.Instance, size, new SceneOptions { RotateButtons = buttons });

    private static List<Primitive> Of(IEnumerable<Primitive> primitives, string id) => [.. primitives.Where(p => p.ObjectId == id)];

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(640, 480)]
    public void Two_68_px_buttons_stand_16_px_from_the_right_edge_and_the_ticker(int width, int height)
    {
        var size = new SceneSize(width, height);
        var top = height - SceneBuilder.TickerStripHeight - 16 - 68;
        var scene = Build(size, true);

        Assert.Equal(new Bounds(width - 152, top, width - 84, top + 68), RotateButtons.Left(size));
        Assert.Equal(new Bounds(width - 84, top, width - 16, top + 68), RotateButtons.Right(size));
        foreach (var (id, box) in new[] { ("rotate:left", RotateButtons.Left(size)), ("rotate:right", RotateButtons.Right(size)) })
        {
            var frame = Assert.Single(scene.Primitives.OfType<PolygonPrimitive>(), p => p.ObjectId == id && p.Part == "rotate_button");
            Assert.Equal([new(box.Left, box.Top), new(box.Right, box.Top), new(box.Right, box.Bottom), new(box.Left, box.Bottom)], frame.Points);
        }

        Assert.DoesNotContain(Build(size, false).Primitives, p => p.Kind == RotateButtons.Kind);
    }

    [Fact]
    public void The_buttons_differ_by_shape_and_show_hover_and_a_tooltip()
    {
        var plain = RotateButtons.Draw(SceneSize.Default, 0);
        var hovered = RotateButtons.Draw(SceneSize.Default, -1);
        static List<Point2> Head(IReadOnlyList<Primitive> all, string id) =>
            [.. ((PolygonPrimitive)all.Single(p => p.ObjectId == id && p.Part == "rotate_head")).Points];

        // Mirror images: the left arrow's head, mirrored within its button, is where the right one's is.
        var mirrored = Head(plain, "rotate:left").Select(p => new Point2(RotateButtons.Left(SceneSize.Default).Left + RotateButtons.Right(SceneSize.Default).Right - p.X, p.Y));
        Assert.Equal(Head(plain, "rotate:right").OrderBy(p => p.X).ThenBy(p => p.Y), mirrored.OrderBy(p => p.X).ThenBy(p => p.Y));
        Assert.Contains(hovered, p => p.ObjectId == "rotate:left" && p.Part == "rotate_button_hover");
        Assert.DoesNotContain(hovered, p => p.ObjectId == "rotate:right" && p.Part == "rotate_button_hover");
        Assert.Contains(hovered.OfType<TextPrimitive>(), t => t.Text == "Rotate left");
        Assert.Contains(RotateButtons.Draw(SceneSize.Default, 1).OfType<TextPrimitive>(), t => t.Text == "Rotate right");
        Assert.Empty(plain.OfType<TextPrimitive>());
        Assert.Equal(Of(plain, "rotate:right").Count, Of(hovered, "rotate:right").Count);
    }

    [Fact]
    public void Each_button_answers_its_own_step()
    {
        var size = SceneSize.Default;

        Assert.Equal(-1, RotateButtons.At(new Point2(1280 - 100, 600), size));
        Assert.Equal(1, RotateButtons.At(new Point2(1280 - 30, 600), size));
        Assert.Equal(0, RotateButtons.At(new Point2(1280 - 200, 600), size));
        Assert.Equal(0, RotateButtons.At(new Point2(1280 - 30, 700), size));
    }
}
