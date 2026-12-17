using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 6 (T040): hover and click name the building over its whole lot, margin included, and over its raised
/// walls; nothing outside the lot or in the gap between two lots (US6 sc.6, FR-019, D3). Building 0's lot has its left
/// corner at (368, 272); its inset body's left corner is at (384, 272).
/// </summary>
public class Us6HoverTests
{
    private static readonly string Name = SceneBuilder.FullLabel(Feature("solid", "Draft", 4, 6));

    [Theory]
    [InlineData(372, 272)]
    [InlineData(432, 302)]
    [InlineData(490, 272)]
    public void Sc6_the_mouse_on_the_lot_margin_names_the_building_and_a_click_selects_it(int x, int y)
    {
        var view = One("solid", "Draft", 4, 6);
        var scene = SceneBuilder.Build(view, []);
        var point = new Point2(x, y);

        Assert.False(Us6LotTests.Inside(Body(0), point), "the point is meant to lie in the margin");
        Assert.DoesNotContain(Of(scene).OfType<PolygonPrimitive>(), p => p.Part.StartsWith("floor_", StringComparison.Ordinal) && Us6LotTests.Inside(p.Points, point));
        Assert.Equal(Name, Hover.At(scene, view, point));
        Assert.Equal(Id, Hover.ObjectAt(scene, point));
    }

    [Theory]
    [InlineData(432, 285)]
    [InlineData(400, 250)]
    public void Sc6_the_mouse_on_the_body_or_a_raised_wall_names_the_building(int x, int y)
    {
        var view = One("solid", "Draft", 4, 6);
        var scene = SceneBuilder.Build(view, []);

        Assert.Equal(Name, Hover.At(scene, view, new Point2(x, y)));
        Assert.Equal(Id, Hover.ObjectAt(scene, new Point2(x, y)));
    }

    [Theory]
    [InlineData(367, 272)]
    [InlineData(432, 239)]
    [InlineData(432, 305)]
    [InlineData(497, 272)]
    public void Sc6_one_pixel_beyond_a_lot_edge_names_nothing(int x, int y)
    {
        var view = One("blueprint", "Draft", 0, 0);
        var scene = SceneBuilder.Build(view, []);

        Assert.Null(Hover.At(scene, view, new Point2(x, y)));
        Assert.Null(Hover.ObjectAt(scene, new Point2(x, y)));
    }

    [Fact]
    public void Sc6_the_gap_between_two_lots_names_nothing()
    {
        var view = ColonyView.Empty with { Features = [Feature("blueprint", "Draft", 0, 0, id: "001-a"), Feature("blueprint", "Draft", 0, 0, id: "002-b", number: 2)] };
        var scene = SceneBuilder.Build(view, []);
        var gap = new Point2(Layout.OriginX + ((11 - 18) * Layout.TileWidth / 4), Layout.OriginY + ((11 + 18) * Layout.TileHeight / 4));

        Assert.Null(Hover.At(scene, view, gap));
        Assert.Null(Hover.ObjectAt(scene, gap));
    }
}
