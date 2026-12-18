using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 6 (T038): what the inset does not move. The literals were taken from the scene built before the
/// lot and the inset (building 0 at tile (3, 8), lot top corner at (432, 240)): heights, floors, the agent's spot, the
/// label anchor, the progress bar and the STALE mark (US6 sc.3, sc.5, sc.7, SC-010).
/// </summary>
public class Us6PinTests
{
    [Fact]
    public void Sc3_floor_heights_and_counts_are_unchanged()
    {
        var scene = Build("solid", "Draft", 4, 6);

        Assert.Equal(16, WallHeight(scene, "floor_solid"));
        Assert.Equal(24, WallHeight(scene, "floor_outline"));
        Assert.Equal(18, Lines(scene, "floor_line").Count);
        Assert.Equal(40, RoofHeight(scene));
    }

    [Fact]
    public void Sc3_the_placeholder_hologram_and_the_30_floor_cap_keep_their_heights()
    {
        Assert.Equal(4, WallHeight(Build("hologram", "Draft", 0, 0), "floor_hologram"));
        var capped = Build("solid", "Draft", 10, 30);
        Assert.Equal(28, WallHeight(capped, "floor_solid"));
        Assert.Equal(92, WallHeight(capped, "floor_outline"));
        Assert.Equal(120, RoofHeight(capped));
    }

    [Fact]
    public void Sc5_the_agent_inside_stands_at_the_lot_center()
    {
        var scene = Build("solid", "Draft", 4, 6, null, new AgentView("Hodor", "house:hodor", "construction-site:001-a"));

        var shadow = Polygons(scene, "agent_shadow", "agent:hodor").Single().Points;
        Assert.Equal(new Point2(432, 272), new Point2((shadow.Min(p => p.X) + shadow.Max(p => p.X)) / 2, (shadow.Min(p => p.Y) + shadow.Max(p => p.Y)) / 2));
    }

    [Fact]
    public void Sc7_the_label_the_bar_and_the_stale_mark_stay_where_they_were()
    {
        var feature = Feature("solid", "Draft", 4, 6) with { StatusSynced = false };
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [feature] }, []);

        var box = scene.Labels.OfType<PolygonPrimitive>().Single(p => p.ObjectId == Id && p.Part == "label_box").Points;
        Assert.Equal((432, 184), ((box.Min(p => p.X) + box.Max(p => p.X)) / 2, box.Max(p => p.Y)));
        Assert.Equal([new(411, 187), new(453, 187), new(453, 193), new(411, 193)], Polygons(scene.WithHover(Id), "progress_bar").Single().Points.ToArray());
        var stale = Polygons(scene, "stale_box").Single().Points;
        Assert.Equal((432, 210), ((stale.Min(p => p.X) + stale.Max(p => p.X)) / 2, stale.Min(p => p.Y)));
        Assert.Equal(212, scene.Primitives.OfType<TextPrimitive>().Single(t => t.ObjectId == Id && t.Part == "stale_text").Position.Y);
    }

    [Fact]
    public void The_building_spot_and_footprint_are_unchanged()
    {
        Assert.Equal(new Tile(3, 8), Layout.BuildingTile(0));
        Assert.Equal(new Point2(432, 240), Diamond(0)[0]);
    }

    /// <summary>The roof's height above the ground: the left corner of the first floor wall against the roof's left corner.</summary>
    private static int RoofHeight(Scene scene)
    {
        var wall = Of(scene).OfType<PolygonPrimitive>().First(p => p.Part.StartsWith("floor_", StringComparison.Ordinal));
        return wall.Points[0].Y - Polygons(scene, "roof").Single().Points[3].Y;
    }
}
