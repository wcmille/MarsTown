using static MarsTown.Scene.Tests.Presence.AnonymousScene;

namespace MarsTown.Scene.Tests.Presence;

/// <summary>017 T016, FR-008, SC-005: every anonymous agent stands on its own spot at its place, at all 8 views.</summary>
public sealed class AnonymousSpotTests
{
    public static TheoryData<string> Places => new() { "center", "building", "plot", "farm" };

    private static PresenceView At(string where, int path) => where switch
    {
        "center" => Row("colony-center", path),
        "building" => Row(Site, path, inside: true),
        "plot" => Row("farm", path, file: PlotA),
        _ => Row("farm", path, file: "src/NoPlot.cs"),
    };

    [Theory]
    [MemberData(nameof(Places))]
    public void One_to_twelve_anonymous_agents_at_a_place_all_stand_apart_at_every_view(string where)
    {
        for (var view = 0; view < 8; view++)
        {
            for (var count = 1; count <= 12; count++)
            {
                var feet = AnonymousFeet(Build([.. Enumerable.Range(0, count).Select(i => At(where, i))], view: view, farm: Farm));
                Assert.Equal(count, feet.Count);
                Assert.True(count == feet.Values.Distinct().Count(), $"{where}, view {view}, {count} agents");
            }
        }
    }

    [Theory]
    [InlineData("colony-center")]
    [InlineData(Site)]
    public void A_lone_anonymous_agent_stands_where_a_lone_named_agent_would(string place)
    {
        var named = Feet(Build([], [Agent("Hodor", Named(place))])).Single().Value;
        var anonymous = AnonymousFeet(Build([Row(place)])).Single().Value;

        Assert.Equal(named, anonymous);
    }

    [Fact]
    public void Anonymous_agents_stand_after_the_named_ones_and_never_on_their_spots()
    {
        var feet = Feet(Build([Row(Site, 0), Row(Site, 1)], [Agent("Hodor", Named(Site, 5)), Agent("Floyd", Named(Site, 6))]));

        Assert.Equal(4, feet.Values.Distinct().Count());
    }

    [Fact]
    public void On_a_plot_it_stands_inside_that_plot_and_another_plot_is_another_spot()
    {
        var scene = Build([Row("farm", file: PlotA)], farm: Farm);
        var feet = AnonymousFeet(scene).Single().Value;
        var pane = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.Part == "farm_pane" && p.ObjectId == "farm-plot:" + PlotA);

        Assert.True(Hover.Contains(pane.Points, feet), $"{feet} not on the plot");
        Assert.NotEqual(feet, AnonymousFeet(Build([Row("farm", file: PlotB)], farm: Farm)).Single().Value);
    }

    [Fact]
    public void A_file_with_no_plot_or_no_farm_stands_at_the_farms_own_spot()
    {
        var farmSpot = Feet(Build([], [Agent("Wright", Named("farm"))], farm: Farm)).Single().Value;

        Assert.Equal(farmSpot, AnonymousFeet(Build([Row("farm", file: "src/NoPlot.cs")], farm: Farm)).Single().Value);
        Assert.Equal(farmSpot, AnonymousFeet(Build([Row("farm", file: PlotA)], farm: null)).Single().Value);
    }

    [Fact]
    public void Named_agents_at_the_farm_keep_their_farm_tiles_when_an_anonymous_agent_is_there()
    {
        var alone = Feet(Build([], [Agent("Wright", Named("farm"))], farm: Farm))["agent:wright"];
        var beside = Feet(Build([Row("farm", file: "src/NoPlot.cs")], [Agent("Wright", Named("farm"))], farm: Farm))["agent:wright"];

        Assert.Equal(alone, beside);
    }
}
