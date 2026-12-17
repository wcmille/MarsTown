using MarsTown.Scene.Sprites;
using static MarsTown.Scene.Tests.CutawayFixture;
using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 4 sc.6 (T066; FR-021): what the cutaway leaves alone. The lot, label, bar, stale mark and stakes
/// stay; the figure is drawn after the building; hover names the building on the lot, the floor and the back walls; the
/// cutaway differs by shape, not color alone; sprites replace only the parts they did.
/// </summary>
public class Us4CutawayAroundTests
{
    private static Scene Stale(params AgentView[] agents)
    {
        var feature = Feature("solid", "Planned", 4, 6) with { StatusSynced = false };
        return SceneBuilder.Build(ColonyView.Empty with { Features = [feature], Agents = agents }, []);
    }

    [Fact]
    public void Sc6_the_lot_label_bar_stale_mark_and_stakes_are_those_of_the_unoccupied_building()
    {
        var empty = Stale(new AgentView("Hodor", "house:hodor", null));
        var open = Stale(ByPlace);

        Assert.Equal("lot", Of(open)[0].Part);
        Assert.Equal(Polygons(empty, "lot"), Polygons(open, "lot"));
        foreach (var part in new[] { "progress_bar", "progress_fill", "stale_box", "stale_mark", "stake_flag" })
        {
            Assert.Equal(Polygons(empty, part), Polygons(open, part));
        }

        Assert.Equal(Lines(empty, "stake"), Lines(open, "stake"));
        Assert.Equal(empty.Labels.Where(p => p.ObjectId == Id), open.Labels.Where(p => p.ObjectId == Id));
        Assert.Equal(TextOf(empty), TextOf(open));
    }

    [Fact]
    public void Sc6_the_figure_and_its_shadow_are_drawn_after_every_part_of_the_building()
    {
        var scene = Build("solid", "Draft", 4, 6, null, ByPlace);
        var order = scene.Primitives.ToList();

        var lastBuilding = order.FindLastIndex(p => p.ObjectId == Id && p.Kind == "building" && p is not TextPrimitive && !p.Part.StartsWith("progress", StringComparison.Ordinal));
        Assert.True(lastBuilding < order.FindIndex(p => p.ObjectId == "agent:hodor" && p.Part == "agent_shadow"));
        Assert.True(lastBuilding < order.FindIndex(p => p.ObjectId == "agent:hodor" && p.Part == "agent"));
    }

    [Theory]
    [InlineData(372, 272)]
    [InlineData(432, 290)]
    [InlineData(400, 240)]
    [InlineData(470, 240)]
    public void Sc6_hover_names_the_building_on_the_margin_the_floor_and_the_back_walls(int x, int y)
    {
        var view = One("solid", "Draft", 4, 6, null, new AgentView("Hodor", "house:hodor", Site));
        var scene = SceneBuilder.Build(view, []);
        var point = new Point2(x, y);

        Assert.Equal(SceneBuilder.FullLabel(view.Features[0]), Hover.At(scene, view, point));
        Assert.Equal(Id, Hover.ObjectAt(scene, point));
    }

    [Theory]
    [InlineData(367, 272)]
    [InlineData(432, 305)]
    [InlineData(497, 272)]
    public void Sc6_hover_names_nothing_one_pixel_beyond_the_lot_beside_the_open_front(int x, int y)
    {
        var view = One("solid", "Draft", 4, 6, null, new AgentView("Hodor", "house:hodor", Site));
        var scene = SceneBuilder.Build(view, []);

        Assert.Null(Hover.ObjectAt(scene, new Point2(x, y)));
    }

    [Fact]
    public void The_cutaway_differs_from_the_closed_building_by_its_parts_not_only_by_color()
    {
        var closed = Build("solid", "Draft", 4, 6, null, new AgentView("Hodor", "house:hodor", null));
        var open = Build("solid", "Draft", 4, 6, null, ByPlace);

        Assert.NotEqual(BodySignature(closed), BodySignature(open));
    }

    [Fact]
    public void With_a_sprite_set_only_sprite_parts_change_the_cutaway_sprite_replaces_the_dashed_line_and_the_back_walls_stay_shapes()
    {
        var view = One("solid", "Draft", 10, 0, null, ByPlace);
        var shapes = SceneBuilder.Build(view, [], null, NoSprites.Instance);
        var sprites = SceneBuilder.Build(view, [], null, new AllSprites());

        Assert.Equal(
            Of(shapes).Where(p => p.Part is not ("cutaway" or "window" or "roof_flag" or "roof_flag_pole")),
            Of(sprites).Where(p => p is not SpritePrimitive));
        Assert.Contains(Of(sprites), p => p is SpritePrimitive { Key: SpriteKey.Cutaway });
        Assert.DoesNotContain(Of(sprites), p => p is PolygonPrimitive { Part: "cutaway" });
        Assert.All(Polygons(sprites, "back_wall"), w => Assert.IsType<PolygonPrimitive>(w));
        Assert.Equal(Polygons(shapes, "back_wall"), Polygons(sprites, "back_wall"));
    }

    private static List<TextPrimitive> TextOf(Scene scene) => [.. Of(scene).OfType<TextPrimitive>()];

    private sealed class AllSprites : ISpriteSet
    {
        public SpriteRef? TryGet(SpriteKey key) => new(key + ".png");
    }

    private sealed class NoSprites : ISpriteSet
    {
        public static readonly NoSprites Instance = new();

        public SpriteRef? TryGet(SpriteKey key) => null;
    }
}
