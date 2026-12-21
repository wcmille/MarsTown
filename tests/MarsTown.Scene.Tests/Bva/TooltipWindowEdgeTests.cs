namespace MarsTown.Scene.Tests.Bva;

public sealed class TooltipWindowEdgeTests
{
    // Boundary: a chip too wide to open right of the mouse (mouse.X + gap + width > window width) in the smallest
    // window, 640 px (MapSession.MinimumSize). FR-026 and the resize edge case say the tooltip stays inside the window;
    // flipped to the left, its box starts left of x = 0 although the box is narrower than the window.
    [Fact]
    public void A_beacon_chip_that_flips_left_in_a_640_px_window_stays_inside_the_window()
    {
        var view = ColonyView.Empty with { Beacons = [new BeaconView("scrooge-finding", "audit-office", "Scrooge", 3, 0)] };
        var scene = SceneBuilder.Build(view, []);
        var shape = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Kind == "beacon" && p.Part == "beacon");
        var center = new Point2((shape.Points.Min(p => p.X) + shape.Points.Max(p => p.X)) / 2, (shape.Points.Min(p => p.Y) + shape.Points.Max(p => p.Y)) / 2);
        var chip = Hover.Chip(scene, view, center)!;
        Assert.Equal("3 open. Belongs over the audit office, which is not on the map. Click to open the list", chip);
        Assert.True(BitmapFont.Measure(chip, 1).Width + 8 < 640);

        var box = Tooltip.Primitives(chip, new Point2(300, 200), 640).OfType<PolygonPrimitive>().Single();

        Assert.InRange(box.Points.Min(p => p.X), 0, 640);
        Assert.InRange(box.Points.Max(p => p.X), 0, 640);
    }
}
