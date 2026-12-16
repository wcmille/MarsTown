namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Feature 014 T007: the scene's fallback today. A presence row at the audit office, the review office or the farm
/// is drawn at the agent's house, because the scene has no spot for those places yet. This is the pin that the
/// drawing tasks (T026-T029) change on purpose once the new mockup is approved.
/// </summary>
public sealed class WorkplaceFallbackTests
{
    private static PresenceView Working(string place) => new("working", "welding", place, false, null, null);

    private static AgentView Agent(string name, PresenceView row) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { Presence = [row] };

    private static Point2 HouseFeet(int index)
    {
        var house = Layout.HouseTile(index);
        var top = Layout.Project(house.X, house.Y + 1);
        return top with { Y = top.Y + (Layout.TileHeight / 2) };
    }

    private static Point2 Feet(Scene scene, string objectId)
    {
        var body = scene.Primitives.Where(p => p.ObjectId == objectId).OfType<PolygonPrimitive>().First(p => p.Part == "agent");
        return new Point2(body.Points[0].X + 6, body.Points[0].Y + 15);
    }

    [Theory]
    [InlineData("Scrooge", "audit-office")]
    [InlineData("Xavier", "review-office")]
    [InlineData("Wright", "farm")]
    public void A_figure_working_at_a_place_with_no_spot_is_drawn_at_its_house(string name, string place)
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Agents = [Agent(name, Working(place))] });

        Assert.Equal(HouseFeet(0), Feet(scene, "agent:" + name.ToLowerInvariant()));
    }

    [Fact]
    public void A_figure_walking_home_from_the_audit_office_is_drawn_at_its_house()
    {
        var walk = new WalkView("audit-office", "house:scrooge", "2026-12-16T10:30:00.000Z", "2026-12-16T10:30:10.000Z");
        var row = new PresenceView("walking", "walking", null, false, walk, null);
        var scene = SceneBuilder.Build(ColonyView.Empty with { Agents = [Agent("Scrooge", row)], PresenceAt = "2026-12-16T10:30:05.000Z" });

        Assert.Equal(HouseFeet(0), Feet(scene, "agent:scrooge"));
    }
}
