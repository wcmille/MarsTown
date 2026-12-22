using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;
using static MarsTown.Scene.Tests.Presence.AnonymousScene;

namespace MarsTown.Scene.Tests.Presence;

/// <summary>What drawing walks costs, counted in walk times parsed.</summary>
public sealed class WalkTimesCostTests
{
    [Fact]
    public void A_walk_s_times_are_parsed_once_however_often_the_same_view_is_drawn_or_asked()
    {
        var walk = new WalkView("colony-center", Site, "2026-12-22T07:00:00.000Z", "2026-12-22T07:00:10.000Z");
        var view = ColonyView.Empty with { Features = [Feature], Anonymous = [Row(Site, animation: "walking", walk: walk)], PresenceAt = Now };
        Scene Draw() => SceneBuilder.Build(view, [], null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions());
        Assert.True(SceneBuilder.WalksAfter(view, DateTimeOffset.Parse(Now, System.Globalization.CultureInfo.InvariantCulture)));
        var first = Draw();
        var parsed = WalkTimes.Parses;

        for (var i = 0; i < 10; i++)
        {
            Assert.True(SceneBuilder.WalksAfter(view, DateTimeOffset.Parse(Now, System.Globalization.CultureInfo.InvariantCulture)));
            Assert.Equal(first.Primitives, Draw().Primitives);
        }

        Assert.Equal(0, WalkTimes.Parses - parsed);
    }
}
