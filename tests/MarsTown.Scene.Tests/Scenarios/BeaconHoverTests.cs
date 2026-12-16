namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 006 T040 (US6 sc.5, sc.6, FR-019, beacons.png panel 2): at rest a beacon shows its shape and count only; with the
/// mouse over it its name label (a hover label of kind <c>beacon</c>) and a tooltip chip with the detail appear. A
/// beacon whose place is not drawn names that place in its tooltip; a focused beacon wears a dashed ring.
/// </summary>
public sealed class BeaconHoverTests
{
    private static PolygonPrimitive Shape(Scene scene, string kind) =>
        scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "beacon:" + kind && p.Part == "beacon");

    private static Point2 Middle(PolygonPrimitive p) =>
        new((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2);

    [Fact]
    public void At_rest_no_beacon_label_shows_and_the_count_does()
    {
        var scene = SceneBuilder.Build(BeaconLayerTests.Fixture());

        Assert.DoesNotContain(scene.Primitives, p => p.Kind == "beacon" && p.Part is "label" or "label_box");
        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.ObjectId == "beacon:scrooge-finding" && t.Text == "3");
        Assert.All(scene.Labels.Where(p => p.Kind == "beacon"), p => Assert.True(p.Part is "label" or "label_box"));
    }

    [Fact]
    public void Over_a_beacon_its_name_label_and_a_tooltip_with_the_detail_show()
    {
        var view = BeaconLayerTests.Fixture();
        var scene = SceneBuilder.Build(view);
        var at = Middle(Shape(scene, "scrooge-finding"));

        Assert.Equal("beacon:scrooge-finding", Hover.ObjectAt(scene, at));
        Assert.Contains(scene.WithHover(Hover.ObjectAt(scene, at)).Primitives.OfType<TextPrimitive>(), t => t.Part == "label" && t.Text == "Scrooge findings");
        Assert.Equal("3 open, 1 needs a decision. Click to open the list", Hover.Chip(scene, view, at));
    }

    [Theory]
    [InlineData("draft-spec", "Draft specs", "2 open. Click to open the list")]
    [InlineData("question", "Questions", "1 open. Click to open the list")]
    [InlineData("merge", "Merge decisions", "1 open. Click to open the list")]
    [InlineData("xavier-suggestion", "Xavier suggestions", "2 open. Click to open the list")]
    public void Each_kind_has_a_short_name_and_a_count_in_its_tooltip(string kind, string name, string chip)
    {
        var view = BeaconLayerTests.Fixture();
        var scene = SceneBuilder.Build(view);
        var at = Middle(Shape(scene, kind));

        Assert.Contains(scene.WithHover("beacon:" + kind).Primitives.OfType<TextPrimitive>(), t => t.Part == "label" && t.Text == name);
        Assert.Equal(chip, Hover.Chip(scene, view, at));
    }

    [Fact]
    public void A_beacon_whose_place_is_not_drawn_names_its_place_in_the_tooltip()
    {
        var view = BeaconLayerTests.Fixture(new AgentView("Hodor", "house:hodor", null));
        var scene = SceneBuilder.Build(view);

        Assert.Equal(
            "3 open, 1 needs a decision. Belongs over the audit office, which is not on the map. Click to open the list",
            Hover.Chip(scene, view, Middle(Shape(scene, "scrooge-finding"))));
    }

    [Fact]
    public void A_focused_beacon_wears_a_dashed_ring_and_the_others_none()
    {
        var scene = SceneBuilder.Build(BeaconLayerTests.Fixture());

        var focused = Beacons.WithFocus(scene, "question");

        var ring = Assert.Single(focused.Primitives.OfType<PolygonPrimitive>(), p => p.Part == "beacon_focus");
        Assert.Equal(("beacon:question", true, Fill.Outline), (ring.ObjectId, ring.Dashed, ring.Fill));
        Assert.Equal(scene, Beacons.WithFocus(scene, null));
        Assert.Equal(scene, Beacons.WithFocus(scene, "not-drawn"));
    }
}
