namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 006 T038 (US6 sc.7, FR-017, beacons.png panel 3c): a beacon's hit area is its shape plus 6 px and wins over what
/// lies under it; outside it the figure or building is hit as before; a press and release more than 4 px apart is a
/// pan, not a click.
/// </summary>
public sealed class BeaconHitTests
{
    private static Scene Build(ColonyView view) => SceneBuilder.Build(view);

    private static PolygonPrimitive Shape(Scene scene, string kind) =>
        scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "beacon:" + kind && p.Part == "beacon");

    private static Point2 Middle(PolygonPrimitive p) =>
        new((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2);

    [Fact]
    public void A_point_in_the_shape_or_within_6_px_of_it_hits_the_beacon()
    {
        var scene = Build(BeaconLayerTests.Fixture());
        var shape = Shape(scene, "question");
        var right = shape.Points.Max(p => p.X);
        var middle = Middle(shape);

        Assert.Equal("question", Beacons.At(scene, middle));
        Assert.Equal("question", Beacons.At(scene, middle with { X = right + 6 }));
        Assert.Null(Beacons.At(scene, middle with { X = right + 8 }));
    }

    [Fact]
    public void A_click_on_empty_ground_hits_no_beacon()
    {
        Assert.Null(Beacons.At(Build(BeaconLayerTests.Fixture()), new Point2(300, 600)));
    }

    [Fact]
    public void Inside_the_hit_area_the_beacon_wins_over_a_building_under_it_and_outside_the_building_is_hit()
    {
        var view = BeaconLayerTests.Fixture() with { Beacons = [BeaconLayerTests.B("scrooge-finding", 3, "audit-office")] };
        var scene = Build(view);
        var office = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == "workplace:audit-office" && p.Part == "office_wall");
        var wall = Middle(office);
        var beacon = Middle(Shape(scene, "scrooge-finding"));
        var moved = Shape(scene, "scrooge-finding") with { Points = [.. Shape(scene, "scrooge-finding").Points.Select(p => new Point2(p.X - beacon.X + wall.X, p.Y - beacon.Y + wall.Y))] };
        var overWall = scene with { Primitives = [.. scene.Primitives.Where(p => p.Part != "beacon"), moved] };

        Assert.Equal("beacon:scrooge-finding", Hover.ObjectAt(overWall, wall));
        Assert.Equal("workplace:audit-office", Hover.ObjectAt(scene, wall));
    }

    [Fact]
    public void Of_two_overlapping_beacons_the_topmost_is_hit()
    {
        var scene = Build(BeaconLayerTests.Fixture());
        var question = Shape(scene, "question");
        var draft = Shape(scene, "draft-spec");
        var onTop = scene with { Primitives = [.. scene.Primitives, draft with { Points = question.Points }] };

        Assert.Equal("draft-spec", Beacons.At(onTop, Middle(question)));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(4, 0, true)]
    [InlineData(3, 3, false)]
    [InlineData(0, 5, false)]
    public void A_press_and_release_more_than_4_px_apart_is_a_pan(int dx, int dy, bool click)
    {
        Assert.Equal(click, Beacons.IsClick(new Point2(100, 100), new Point2(100 + dx, 100 + dy)));
    }

    [Fact]
    public void The_beacons_are_listed_in_drawing_order()
    {
        Assert.Equal(["draft-spec", "question", "merge", "xavier-suggestion", "scrooge-finding"], Beacons.Kinds(Build(BeaconLayerTests.Fixture())));
    }
}
