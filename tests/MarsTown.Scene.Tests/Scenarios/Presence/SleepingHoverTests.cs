namespace MarsTown.Scene.Tests.Scenarios.Presence;

/// <summary>
/// Spec 005 US7.8, FR-022 (task T041): the hover text of a house with a sleeper and of the sleeper itself. A house
/// with a sleeper reads "Hodor · asleep"; the sleeper reads "Hodor · branch · worktree" (no worktree: "Hodor ·
/// asleep"); an empty house reads "Hodor". Nothing else changes.
/// </summary>
public class SleepingHoverTests
{
    private const string Site004 = "construction-site:004-map-ui-shell";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    private static PresenceView Asleep(string? path = null, string? branch = null) =>
        new("sleeping", "sleeping", null, false, null, null) { WorktreePath = path, Branch = branch };

    private static PresenceView Welding(string? path = null) =>
        new("working", "welding", Site004, true, null, null) { WorktreePath = path, Branch = path is null ? null : "main" };

    private static ColonyView View(params PresenceView[] rows) =>
        ColonyView.Empty with { Features = [A], Agents = [new AgentView("Hodor", "house:hodor", null) { Presence = [.. rows] }] };

    private static string? HoverAt(ColonyView view, Point2 point) => Hover.At(SceneBuilder.Build(view), view, point);

    /// <summary>The middle of the house's footprint, on its walls below the opening.</summary>
    private static Point2 HouseWall()
    {
        var house = Layout.HouseTile(0);
        return Layout.Project(house.X, house.Y) with { Y = Layout.Project(house.X, house.Y).Y + 16 };
    }

    /// <summary>The middle of the drawn sleeper's lying body.</summary>
    private static Point2 Sleeper(ColonyView view)
    {
        var body = SceneBuilder.Build(view).Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "agent_lying");
        return new Point2((body.Points.Min(p => p.X) + body.Points.Max(p => p.X)) / 2, (body.Points.Min(p => p.Y) + body.Points.Max(p => p.Y)) / 2);
    }

    [Fact]
    public void A_house_with_one_sleeper_and_the_sleeper_with_no_worktree_read_Hodor_asleep()
    {
        var view = View(Asleep());

        Assert.Equal("Hodor · asleep", HoverAt(view, HouseWall()));
        Assert.Equal("Hodor · asleep", HoverAt(view, Sleeper(view)));
    }

    [Fact]
    public void A_sleeper_with_a_worktree_reads_name_branch_and_worktree_and_hits_before_its_house()
    {
        var view = View(Asleep("C:/work/a", "fix-parser"), Welding("C:/work/b"));

        Assert.Equal("Hodor · fix-parser · C:/work/a", HoverAt(view, Sleeper(view)));
        Assert.Equal("Hodor · asleep", HoverAt(view, HouseWall()));
    }

    [Fact]
    public void With_three_sleeping_rows_the_house_reads_asleep_and_the_one_figure_is_the_first_in_path_order()
    {
        var view = View(Asleep("C:/work/c", "c"), Asleep("C:/work/a", "fix-parser"), Asleep("C:/work/b", "b"), Welding("C:/work/d"));

        Assert.Equal("Hodor · asleep", HoverAt(view, HouseWall()));
        Assert.Equal("Hodor · fix-parser · C:/work/a", HoverAt(view, Sleeper(view)));
    }

    [Fact]
    public void An_empty_house_reads_the_agent_name_and_nothing_else_reads_text()
    {
        var view = View(Welding("C:/work/b"));

        Assert.Equal("Hodor", HoverAt(view, HouseWall()));
        Assert.Null(HoverAt(view, new Point2(5, 5)));
    }

    [Fact]
    public void A_working_figure_with_a_worktree_inside_a_building_still_shows_the_buildings_text()
    {
        var view = View(Welding("C:/work/b"));
        var scene = SceneBuilder.Build(view);
        var agent = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == "agent:hodor" && p.Part == "agent");
        var point = new Point2(agent.Points[0].X + 6, agent.Points[0].Y + 6);

        Assert.StartsWith("004 Map", Hover.At(scene, view, point), StringComparison.Ordinal);
    }
}
