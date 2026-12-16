namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Feature 014 T024 (FR-008, FR-010, workplaces.png panels 1a, 1b, 2b): the audit office, a labeled box, and the review
/// office, a labeled hexagonal prism, drawn only when a known agent lists their type.
/// </summary>
public sealed class WorkplaceSceneTests
{
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    internal static AgentView Agent(string name, params string[] types) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [.. types] };

    private static Scene Build(params AgentView[] agents) =>
        SceneBuilder.Build(ColonyView.Empty with { Features = [A], Agents = agents });

    /// <summary>The object's primitives as drawn with the mouse over it, so its hover label is among them (FR-020).</summary>
    private static List<Primitive> Of(Scene scene, string objectId) => [.. scene.WithHover(objectId).Primitives.Where(p => p.ObjectId == objectId)];

    [Fact]
    public void With_no_agent_listing_the_office_types_nothing_of_them_is_drawn()
    {
        var scene = Build(Agent("Hodor", "construction-site"), Agent("Wright", "farm"));

        Assert.DoesNotContain(scene.Primitives, p => p.Kind == "workplace");
        Assert.DoesNotContain(scene.Primitives.OfType<TextPrimitive>(), t => t.Text.EndsWith(" OFFICE", StringComparison.Ordinal));
    }

    [Fact]
    public void A_colony_without_the_office_types_is_drawn_as_before_primitive_for_primitive()
    {
        var plain = SceneBuilder.Build(ColonyView.Empty with { Features = [A], Agents = [new AgentView("Hodor", "house:hodor", null)] });

        Assert.Equal(plain.Primitives, Build(Agent("Hodor", "construction-site")).Primitives);
    }

    [Fact]
    public void With_Scrooge_listing_it_the_audit_office_is_a_box_on_its_tile_labeled_AUDIT_OFFICE()
    {
        var scene = Build(Agent("Scrooge", "audit-office"));

        var office = Of(scene, "workplace:audit-office");
        var walls = office.OfType<PolygonPrimitive>().Where(p => p.Part == "office_wall").ToList();
        Assert.Equal(2, walls.Count);
        Assert.Equal([Layout.Project(0, 4), Layout.Project(2, 4)], walls[0].Points.Take(2));
        Assert.Equal(4, office.OfType<PolygonPrimitive>().Single(p => p.Part == "office_roof").Points.Count);
        Assert.Contains(office.OfType<TextPrimitive>(), t => t.Part == "label" && t.Text == "AUDIT OFFICE");
        Assert.DoesNotContain(scene.Primitives, p => p.ObjectId == "workplace:review-office");
    }

    [Fact]
    public void With_Xavier_listing_it_the_review_office_is_a_hexagonal_prism_labeled_REVIEW_OFFICE()
    {
        var scene = Build(Agent("Xavier", "review-office"));

        var office = Of(scene, "workplace:review-office");
        Assert.Equal(6, office.OfType<PolygonPrimitive>().Single(p => p.Part == "office_roof").Points.Count);
        Assert.Equal(3, office.OfType<PolygonPrimitive>().Count(p => p.Part == "office_wall"));
        Assert.Contains(office.OfType<TextPrimitive>(), t => t.Part == "label" && t.Text == "REVIEW OFFICE");
        Assert.DoesNotContain(scene.Primitives, p => p.ObjectId == "workplace:audit-office");
    }

    [Fact]
    public void An_idle_office_has_dark_windows_and_a_closed_roof()
    {
        var office = Of(Build(Agent("Scrooge", "audit-office")), "workplace:audit-office");

        Assert.Contains(office, p => p.Part == "office_window");
        Assert.All(office.OfType<PolygonPrimitive>().Where(p => p.Part == "office_window"), w => Assert.Equal(Palette.Door, w.Color));
        Assert.DoesNotContain(office, p => p.Part == "cutaway");
    }

    [Fact]
    public void The_scene_is_a_pure_function_of_its_input()
    {
        AgentView[] agents = [Agent("Scrooge", "audit-office"), Agent("Xavier", "review-office")];

        Assert.Equal(Build(agents).Primitives, Build(agents).Primitives);
    }

    [Fact]
    public void The_reader_reads_each_agents_workplace_types()
    {
        var view = ColonyReader.Read("""{"model_version":1,"agents":[{"name":"Scrooge","house":"house:scrooge","workplace_types":["audit-office",3]},{"name":"Hodor"}]}""");

        Assert.Equal(["audit-office"], view.Agents[0].WorkplaceTypes);
        Assert.Empty(view.Agents[1].WorkplaceTypes);
    }
}
