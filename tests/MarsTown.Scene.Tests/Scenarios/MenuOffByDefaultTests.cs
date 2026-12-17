using MarsTown.Scene.Menu;
using MarsTown.Scene.Tests.Pins;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 016 T027 (FR-025, D12, characterization): without the menu option the scene is exactly what it was before this
/// feature; the pinned scenes of <see cref="SceneOutputPinTests"/> hold no menu primitive, and building them with
/// <see cref="SceneOptions.None"/> gives the same scene.
/// </summary>
public sealed class MenuOffByDefaultTests
{
    private static readonly TickerLine[] Lines = [new("Hodor", "t1", "built a floor", false), new(Ticker.Watney, "t2", "noted", true)];

    [Fact]
    public void No_pinned_scene_holds_a_menu_primitive()
    {
        foreach (var (name, scene) in SceneOutputPinTests.Scenes())
        {
            Assert.DoesNotContain(scene.Primitives, p => p.Kind == MenuLayout.Kind || p.Part.StartsWith("menu_", StringComparison.Ordinal) || p.ObjectId.StartsWith("menu:", StringComparison.Ordinal));
            Assert.False(name.Length == 0);
        }
    }

    [Theory]
    [InlineData("three-specs.json")]
    [InlineData("empty.json")]
    [InlineData("agents.json")]
    [InlineData("stale.json")]
    public void Building_with_no_options_equals_building_as_before(string fixture)
    {
        var view = ColonyReader.Read(Fixture.Text(fixture));
        foreach (var size in new[] { SceneSize.Default, new SceneSize(640, 480), new SceneSize(1920, 1080) })
        {
            var before = SceneBuilder.Build(view, Lines, null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, size);
            var after = SceneBuilder.Build(view, Lines, null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, size, SceneOptions.None);

            Assert.Equal(before, after);
            Assert.Null(SceneOptions.None.ProjectMenu);
        }
    }
}
