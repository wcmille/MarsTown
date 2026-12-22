using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Performance;

/// <summary>S4/G4: while a figure walks, a frame draws the figures again but not the rest of the map.</summary>
public sealed class SceneCacheTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-16T10:00:02Z", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void Frames_of_one_colony_build_the_map_once_and_draw_the_walker_where_a_fresh_build_does()
    {
        var view = ColonyReader.Read(Fixture.Text("presence.json"));
        var cache = new SceneCache();
        TickerLine[] ticker = [new("Hodor", "t1", "built a floor", false)];

        var frames = Enumerable.Range(0, 3).Select(i => cache.Build(view, ticker, null, EmptySpriteSet.Instance, SceneSize.Default, At(Start.AddSeconds(3 * i)))).ToList();

        Assert.Equal(1, cache.WorldBuilds);
        Assert.NotEqual(SceneText.Serialize(frames[0]), SceneText.Serialize(frames[1]));
        for (var i = 0; i < frames.Count; i++)
        {
            var fresh = SceneBuilder.Build(view, ticker, null, EmptySpriteSet.Instance, SceneSize.Default, At(Start.AddSeconds(3 * i)));
            Assert.Equal(SceneText.Serialize(fresh), SceneText.Serialize(frames[i]));
        }
    }

    [Fact]
    public void A_new_colony_view_or_heading_builds_the_map_again()
    {
        var view = ColonyReader.Read(Fixture.Text("presence.json"));
        var cache = new SceneCache();
        cache.Build(view, [], null, EmptySpriteSet.Instance, SceneSize.Default, At(Start));

        var reread = ColonyReader.Read(Fixture.Text("three-specs.json"));
        var scene = cache.Build(reread, [], null, EmptySpriteSet.Instance, SceneSize.Default, At(Start));
        var turned = cache.Build(reread, [], null, EmptySpriteSet.Instance, SceneSize.Default, At(Start) with { View = 3 });

        Assert.Equal(3, cache.WorldBuilds);
        Assert.Equal(SceneText.Serialize(SceneBuilder.Build(reread, [], null, EmptySpriteSet.Instance, SceneSize.Default, At(Start))), SceneText.Serialize(scene));
        Assert.Equal(SceneText.Serialize(SceneBuilder.Build(reread, [], null, EmptySpriteSet.Instance, SceneSize.Default, At(Start) with { View = 3 })), SceneText.Serialize(turned));
    }

    private static SceneOptions At(DateTimeOffset at) => new() { At = at, RotateButtons = true };
}
