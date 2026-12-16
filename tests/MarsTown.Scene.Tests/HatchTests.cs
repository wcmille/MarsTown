namespace MarsTown.Scene.Tests;

/// <summary>Hatching for stale marks: diagonal lines clipped to a convex polygon (research R8).</summary>
public class HatchTests
{
    [Fact]
    public void A_square_is_hatched_with_diagonals_every_spacing_pixels()
    {
        Point2[] square = [new(0, 0), new(10, 0), new(10, 10), new(0, 10)];

        Assert.Equal(
            [(new Point2(0, 5), new Point2(5, 0)), (new Point2(0, 10), new Point2(10, 0)), (new Point2(5, 10), new Point2(10, 5))],
            Hatch.Lines(square, 5));
    }

    [Fact]
    public void A_diamond_is_hatched_inside_its_edges()
    {
        Point2[] diamond = [new(20, 0), new(40, 10), new(20, 20), new(0, 10)];

        var lines = Hatch.Lines(diamond, 10);

        Assert.Equal(3, lines.Count);
        Assert.All(lines, l => Assert.InRange(l.From.X, 0, l.To.X));
        Assert.All(lines, l => Assert.Equal(l.From.X + l.From.Y, l.To.X + l.To.Y));
    }

    [Fact]
    public void A_polygon_smaller_than_the_spacing_gets_no_lines()
    {
        Assert.Empty(Hatch.Lines([new(1, 1), new(3, 1), new(3, 3)], 10));
    }
}
