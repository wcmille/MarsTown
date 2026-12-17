namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Tasks T055 and T056, US9: which object the mouse is over, and the tooltip chip that never repeats the label (FR-020, FR-023, D1).</summary>
public sealed class Us9HoverTargetTests
{
    private const string Building = "building:004-map-ui-shell";

    private static readonly FeatureView Feature = new("004-map-ui-shell", 4, "Map, UI Shell and Watney's Data Core", "Planned", true, "solid", 4, 6, false, 0.4);

    private static ColonyView HodorInside() => ColonyView.Empty with
    {
        Features = [Feature],
        Agents = [new AgentView("Hodor", "house:hodor", "construction-site:004-map-ui-shell")],
    };

    private static Point2 Body(Scene scene, string objectId, string part) =>
        Center(scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == objectId && p.Part == part));

    private static Point2 Center(PolygonPrimitive p) =>
        new((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2);

    [Fact]
    public void Sc4_the_topmost_body_wins_a_figure_in_front_of_a_building_gives_the_figure()
    {
        var scene = SceneBuilder.Build(HodorInside());

        Assert.Equal("agent:hodor", Hover.ObjectAt(scene, Body(scene, "agent:hodor", "agent")));
    }

    [Fact]
    public void Sc4_on_the_building_wall_away_from_the_figure_the_building_wins()
    {
        var scene = SceneBuilder.Build(HodorInside());
        // 012 FR-021: with an agent inside, the building draws its back walls, not its front walls.
        var wall = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == Building && p.Part == "back_wall");
        var corner = wall.Points.OrderBy(p => p.X).First();

        Assert.Equal(Building, Hover.ObjectAt(scene, new Point2(corner.X + 3, corner.Y)));
    }

    [Fact]
    public void Sc5_a_label_is_never_a_target()
    {
        var scene = SceneBuilder.Build(HodorInside());
        var hovered = scene.WithHover(Building);
        var label = hovered.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "label_box");
        var onLabel = new Point2(label.Points.Min(p => p.X) + 2, label.Points.Min(p => p.Y) + 2);

        Assert.Equal(Hover.ObjectAt(scene, onLabel), Hover.ObjectAt(hovered, onLabel));
        Assert.NotEqual(Building, Hover.ObjectAt(hovered, onLabel));
    }

    [Fact]
    public void Ground_and_empty_space_give_null()
    {
        var scene = SceneBuilder.Build(HodorInside());

        Assert.Null(Hover.ObjectAt(scene, new Point2(5, 5)));
        Assert.Null(Hover.ObjectAt(scene, Layout.Project(12, 1)));
    }

    [Fact]
    public void Moving_from_one_object_to_another_changes_the_id_at_once()
    {
        var scene = SceneBuilder.Build(HodorInside());
        var house = Layout.HouseTile(0);
        var onHouse = Layout.Project(house.X, house.Y) with { Y = Layout.Project(house.X, house.Y).Y + 16 };

        Assert.Equal("house:hodor", Hover.ObjectAt(scene, onHouse));
        Assert.Equal("data-core", Hover.ObjectAt(scene, Body(scene, "data-core", "core")));
    }

    [Fact]
    public void Sc6_an_alien_gives_its_id_and_a_tooltip_but_no_label()
    {
        var view = AlienSiteTests.With(0, 1, AlienSiteTests.Site(0, "home", 1, AlienSiteTests.Shape("a", "open", 0)));
        var scene = SceneBuilder.Build(view);
        var alien = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.Kind == "alien");

        var id = Hover.ObjectAt(scene, Center(alien));

        Assert.Equal(alien.ObjectId, id);
        Assert.Equal(scene.Primitives, scene.WithHover(id).Primitives);
        Assert.NotNull(Hover.Chip(scene, view, Center(alien)));
    }

    [Fact]
    public void D1_the_chip_is_skipped_when_it_would_repeat_the_label()
    {
        var view = HodorInside();
        var scene = SceneBuilder.Build(view);
        var house = Layout.HouseTile(0);

        Assert.Null(Hover.Chip(scene, view, Layout.Project(house.X, house.Y) with { Y = Layout.Project(house.X, house.Y).Y + 16 }));
        Assert.Null(Hover.Chip(scene, view, Body(scene, Building, "back_wall"))); // 012 FR-021: the open building draws back walls
    }

    [Fact]
    public void D1_a_building_chip_keeps_only_the_detail_beyond_its_label()
    {
        var scrooge = new AgentView("Scrooge", "house:scrooge", null)
        {
            WorkplaceTypes = ["audit-office"],
            Presence = [new("working", "welding", "construction-site:004-map-ui-shell", true, null, null)],
        };
        var view = ColonyView.Empty with { Features = [Feature], Agents = [scrooge] };
        var scene = SceneBuilder.Build(view);
        // 012 FR-021: with an agent inside, the building draws its back walls, not its front walls.
        var wall = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == Building && p.Part == "back_wall");

        Assert.Equal("Scrooge auditing", Hover.Chip(scene, view, new Point2(wall.Points.Min(p => p.X) + 3, wall.Points.OrderBy(p => p.X).First().Y)));
    }
}
