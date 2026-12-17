using MarsTown.Scene.Sprites;
using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Sprites;

/// <summary>Spec 012 User Story 5 (T022): sprites replace a part's shapes, with a shape fallback, and never change the colony (FR-010, SC-007).</summary>
public class SpriteSceneTests
{
    private static ColonyView View => ColonyView.Empty with
    {
        Features =
        [
            Feature("blueprint", "Planned", 0, 0),
            Feature("hologram", "Draft", 0, 0, id: "002-b", number: 2),
            Feature("solid", "Planned", 4, 6, id: "003-c", number: 3),
            Feature("solid", "Built", 10, 0, id: "004-d", number: 4),
        ],
        Agents = [new AgentView("Hodor", "house:hodor", "construction-site:003-c")],
    };

    [Fact]
    public void Sc2_with_no_sprite_set_the_scene_equals_the_scene_drawn_without_one()
    {
        var plain = SceneBuilder.Build(View, [], null);
        var empty = SceneBuilder.Build(View, [], null, EmptySpriteSet.Instance);

        Assert.Equal(plain, empty);
        Assert.Equal(SceneText.Serialize(plain), SceneText.Serialize(empty));
    }

    [Fact]
    public void Sc1_a_solid_floor_sprite_replaces_the_solid_floor_shapes_with_one_sprite_per_solid_floor()
    {
        var scene = SceneBuilder.Build(View, [], null, new Set(SpriteKey.SolidFloor));
        var plain = SceneBuilder.Build(View, [], null);

        Assert.Empty(Polygons(scene, "floor_solid", "building:003-c"));
        Assert.Empty(Polygons(scene, "floor_solid", "building:004-d"));

        // 012 FR-021: Hodor is inside 003-c, which draws its back walls as shapes and no solid floor to replace.
        Assert.Empty(Sprites(scene, "building:003-c"));
        Assert.Equal(Polygons(plain, "back_wall", "building:003-c"), Polygons(scene, "back_wall", "building:003-c"));
        Assert.Equal(10, Sprites(scene, "building:004-d").Count);
        Assert.All(Sprites(scene), s => Assert.Equal((SpriteKey.SolidFloor, "floor_solid", "solidfloor.png"), (s.Key, s.Part, s.Path)));
        Assert.Equal(Without(plain, "floor_solid"), Without(scene, "floor_solid", "sprite"));
    }

    [Fact]
    public void Each_floor_sprite_covers_its_own_floor_from_the_ground_up()
    {
        // 012 FR-021: 003-c is open (Hodor inside), so the closed finished 004-d is read.
        var sprites = Sprites(SceneBuilder.Build(View, [], null, new Set(SpriteKey.SolidFloor)), "building:004-d");

        Assert.Equal(10, sprites.Count);
        var tops = sprites.Select(s => s.TopLeft.Y).ToList();
        Assert.Equal(tops.OrderByDescending(y => y), tops);
        Assert.All(tops.Zip(tops.Skip(1)), pair => Assert.Equal(SceneBuilder.FloorHeight, pair.First - pair.Second));
        Assert.All(sprites, s => Assert.True(s.Width > 0 && s.Height > 0));
    }

    [Fact]
    public void Sc1_a_partial_set_with_only_a_roof_replaces_only_the_roof()
    {
        var scene = SceneBuilder.Build(View, [], null, new Set(SpriteKey.Roof));

        Assert.DoesNotContain(scene.Primitives, p => p.Part == "roof" && p.Kind == "building" && p is not SpritePrimitive);
        Assert.Single(Sprites(scene, "building:004-d"));
        Assert.Contains(Polygons(scene, "floor_solid", "building:004-d"), p => p.Fill == Fill.Solid);
        Assert.Contains(scene.Primitives, p => p.Part == "cutaway");
    }

    [Theory]
    [InlineData(SpriteKey.Blueprint, "blueprint", "building:001-a", 1)]
    [InlineData(SpriteKey.Hologram, "floor_hologram", "building:002-b", 1)]
    [InlineData(SpriteKey.OutlineFloor, "floor_outline", "building:003-c", 0)] // 012 FR-021: open, no outline floor; see the closed case below
    [InlineData(SpriteKey.Cutaway, "cutaway", "building:003-c", 1)]
    [InlineData(SpriteKey.Window, "window", "building:004-d", 4)]
    [InlineData(SpriteKey.RoofFlag, "roof_flag", "building:004-d", 1)]
    [InlineData(SpriteKey.Stakes, "stake", "building:003-c", 4)]
    public void Each_key_replaces_its_part(SpriteKey key, string part, string objectId, int count)
    {
        var scene = SceneBuilder.Build(View, [], null, new Set(key));

        Assert.DoesNotContain(scene.Primitives, p => p.ObjectId == objectId && p.Part == part && p is not SpritePrimitive);
        Assert.Equal(count, Sprites(scene, objectId).Count);
    }

    [Fact]
    public void An_outline_floor_sprite_replaces_the_outline_floors_of_a_closed_building()
    {
        var scene = SceneBuilder.Build(View with { Agents = [] }, [], null, new Set(SpriteKey.OutlineFloor));

        Assert.Empty(Polygons(scene, "floor_outline", "building:003-c"));
        Assert.Equal(6, Sprites(scene, "building:003-c").Count);
    }

    [Fact]
    public void Sc2_a_missing_key_falls_back_to_the_shapes()
    {
        Assert.Equal(SceneBuilder.Build(View, [], null), SceneBuilder.Build(View, [], null, new Set()));
    }

    [Fact]
    public void Sc3_drawing_with_sprites_leaves_the_colony_view_unchanged()
    {
        var json = Fixture.Text("progress.json");
        var view = ColonyReader.Read(json);
        var before = view with { };

        _ = SceneBuilder.Build(view, [], null, new Set(Enum.GetValues<SpriteKey>()));

        Assert.Equal(before, view);
        Assert.Equal(ColonyReader.Read(json).Features, view.Features);
    }

    private static List<SpritePrimitive> Sprites(Scene scene, string? objectId = null) =>
        scene.Primitives.OfType<SpritePrimitive>().Where(s => objectId is null || s.ObjectId == objectId).ToList();

    private static List<Primitive> Without(Scene scene, params string[] parts) =>
        scene.Primitives.Where(p => !parts.Contains(p.Part) && p is not SpritePrimitive).ToList();

    /// <summary>A sprite set with the given keys, each at <c>key.png</c> in lower case.</summary>
    private sealed class Set(params SpriteKey[] keys) : ISpriteSet
    {
        public SpriteRef? TryGet(SpriteKey key) =>
            keys.Contains(key) ? new SpriteRef(key.ToString().ToLowerInvariant() + ".png") : null;
    }
}
