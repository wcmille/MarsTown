namespace MarsTown.Scene.Tests;

/// <summary>Dashed lines are split into whole-pixel segments, 4 pixels drawn and 3 left out.</summary>
public class DashesTests
{
    [Fact]
    public void A_horizontal_line_is_split_into_four_on_three_off()
    {
        Assert.Equal(
            [(new Point2(0, 0), new Point2(4, 0)), (new Point2(7, 0), new Point2(11, 0)), (new Point2(14, 0), new Point2(16, 0))],
            Dashes.Segments(new Point2(0, 0), new Point2(16, 0)));
    }

    [Fact]
    public void A_diagonal_line_is_split_along_its_length()
    {
        Assert.Equal(
            [(new Point2(10, 10), new Point2(14, 12)), (new Point2(16, 13), new Point2(20, 15))],
            Dashes.Segments(new Point2(10, 10), new Point2(20, 15)));
    }

    [Fact]
    public void A_zero_length_line_gives_no_segments()
    {
        Assert.Empty(Dashes.Segments(new Point2(3, 3), new Point2(3, 3)));
    }
}
