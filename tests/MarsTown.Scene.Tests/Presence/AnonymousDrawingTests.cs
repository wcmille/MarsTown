using static MarsTown.Scene.Tests.Presence.AnonymousScene;

namespace MarsTown.Scene.Tests.Presence;

/// <summary>017 T017, US1, US6, FR-006, FR-007: the red figure, its walk, its tags, and not by color alone.</summary>
public sealed class AnonymousDrawingTests
{
    private const string Id = "anon:explore:0";

    private static List<Primitive> Of(Scene scene, string id = Id) => [.. scene.Primitives.Where(p => p.ObjectId == id)];

    [Fact]
    public void The_body_is_the_anonymous_red_with_the_white_chevron_and_no_initial_letter()
    {
        var figure = Of(Build([Row("colony-center")]));

        var body = Assert.Single(figure.OfType<PolygonPrimitive>(), p => p.Part == "agent");
        Assert.Equal(Palette.Anonymous, body.Color);
        Assert.Equal("agent", body.Kind);
        Assert.DoesNotContain(figure, p => p.Part == "agent_initial");
        Assert.Equal(2, figure.OfType<PolygonPrimitive>().Count(p => p.Part == AnonymousMark && p.Color == Palette.LabelText));
    }

    private const string AnonymousMark = "anonymous_mark";

    [Fact]
    public void No_house_is_drawn_for_it_and_a_named_agent_is_never_red()
    {
        var scene = Build([Row("colony-center")], [Agent("Hodor", Named("colony-center"))]);

        Assert.Equal(["house:hodor"], scene.Primitives.Where(p => p.Kind == "house").Select(p => p.ObjectId).Distinct());
        Assert.DoesNotContain(scene.Primitives, p => p.ObjectId == "agent:hodor" && AnonymousPaletteTests.UsesAnonymousRed(p));
    }

    [Theory]
    [InlineData("welding", "*")]
    [InlineData("standing_with_question_mark", "?")]
    public void States_keep_their_tags(string animation, string tag)
    {
        var figure = Of(Build([Row(Site, animation: animation, inside: true)]));
        Assert.Contains(figure.OfType<TextPrimitive>(), t => t.Part == "state_tag" && t.Text == tag);
    }

    [Fact]
    public void Walking_from_the_center_to_the_building_follows_the_clock_with_the_walk_cycle()
    {
        var walk = new WalkView("colony-center", Site, "2026-12-22T07:00:00.000Z", "2026-12-22T07:00:10.000Z");
        var row = Row(Site, animation: "walking", walk: walk);
        Point2 FeetAt(string at) => AnonymousFeet(Build([row], at: at))[Id];

        var start = FeetAt("2026-12-22T07:00:00.000Z");
        var middle = FeetAt("2026-12-22T07:00:05.000Z");
        var end = FeetAt("2026-12-22T07:00:10.000Z");
        Assert.Equal(AnonymousFeet(Build([Row("colony-center")]))[Id], start);
        Assert.Equal(AnonymousFeet(Build([Row(Site)]))[Id], end);
        Assert.NotEqual(start, middle);
        Assert.NotEqual(end, middle);
        Assert.Contains(Of(Build([row], at: "2026-12-22T07:00:05.000Z")).OfType<TextPrimitive>(), t => t.Text == ">>");

        var legs = Enumerable.Range(0, 4).Select(f => Of(Build([row], at: $"2026-12-22T07:00:05.{f * 125:000}Z")).Count(p => p.Part == "agent_leg")).ToList();
        Assert.Equal([0, 1, 2, 1], legs);
    }

    [Fact]
    public void A_walk_between_two_plots_goes_from_one_plot_to_the_other()
    {
        var walk = new WalkView("farm", "farm", "2026-12-22T07:00:00.000Z", "2026-12-22T07:00:10.000Z") { FromFile = PlotA, ToFile = PlotB };
        var row = Row("farm", animation: "walking", walk: walk, file: PlotB);

        Assert.Equal(AnonymousFeet(Build([Row("farm", file: PlotA)], farm: Farm))[Id], AnonymousFeet(Build([row], at: walk.StartedAt, farm: Farm))[Id]);
        Assert.Equal(AnonymousFeet(Build([Row("farm", file: PlotB)], farm: Farm))[Id], AnonymousFeet(Build([row], at: walk.EndsAt, farm: Farm))[Id]);
    }

    [Fact]
    public void At_a_building_it_opens_the_cutaway_as_a_named_agent_does()
    {
        static List<Primitive> Building(Scene scene) => [.. scene.Primitives.Where(p => p.Kind == "building")];
        var named = Building(Build([], [Agent("Hodor", Named(Site) with { InsideBuilding = true })]));

        Assert.Equal(named, Building(Build([Row(Site, inside: true)])));
        Assert.NotEqual(named, Building(Build([Row(Site, inside: false)])));
    }

    [Fact]
    public void At_the_colony_center_it_opens_the_center_as_a_named_agent_does()
    {
        static List<Primitive> Center(Scene scene) => [.. scene.Primitives.Where(p => p.Kind == "colony-center" && p.Part is not ("label" or "label_box"))];

        Assert.NotEqual(Center(Build([])), Center(Build([Row("colony-center")])));
    }

    [Fact]
    public void Without_colors_it_differs_from_every_named_figure()
    {
        var scene = Build([Row("colony-center", 0)], [Agent("Hodor", Named(Site, 1)), Agent("Belle", Named(Site, 2)), Agent("Floyd", Named(Site, 3))]);
        var feet = Feet(scene);
        var anonymous = AlienNotByColorAloneTests.Signature(scene, Id, feet[Id]);

        foreach (var id in new[] { "agent:hodor", "agent:belle", "agent:floyd" })
        {
            Assert.NotEqual(anonymous, AlienNotByColorAloneTests.Signature(scene, id, feet[id]));
        }
    }

    [Fact]
    public void A_place_not_on_the_map_draws_no_figure()
    {
        Assert.Empty(AnonymousFeet(Build([Row("moon-base")])));
    }

    [Fact]
    public void Two_rows_get_two_ids_by_their_index()
    {
        Assert.Equal(["anon:anonymous:1", "anon:explore:0"], AnonymousFeet(Build([Row("colony-center", 0), Row("colony-center", 1, name: null)])).Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void No_existing_scene_changes_when_there_are_no_anonymous_rows()
    {
        var view = ColonyReader.Read(Fixture.Text("presence.json"));
        Assert.Equal(SceneBuilder.Build(view, []), SceneBuilder.Build(view with { Anonymous = [] }, []));
    }
}
