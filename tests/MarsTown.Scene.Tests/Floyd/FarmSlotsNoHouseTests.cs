namespace MarsTown.Scene.Tests.Floyd;

public sealed class FarmSlotsNoHouseTests
{
    private static Point2 FeetOf(Scene scene, string objectId)
    {
        var shadow = scene.Primitives.OfType<PolygonPrimitive>()
            .Single(p => p.ObjectId == objectId && p.Part == "agent_shadow");
        return new Point2(
            (shadow.Points.Min(q => q.X) + shadow.Points.Max(q => q.X)) / 2,
            (shadow.Points.Min(q => q.Y) + shadow.Points.Max(q => q.Y)) / 2);
    }

    [Fact]
    public void Agent_without_house_at_farm_does_not_displace_other_agents_from_slot_zero()
    {
        var wright = new AgentView("Wright", "house:wright", "farm")
        {
            Presence = [new PresenceView("working", "digging", "farm", false, null, null)],
        };
        var watney = new AgentView("Watney", null, "farm")
        {
            Presence = [new PresenceView("working", "digging", "farm", false, null, null)],
        };

        var alone = SceneBuilder.Build(ColonyView.Empty with { Agents = [wright] }, []);
        var withWatney = SceneBuilder.Build(ColonyView.Empty with { Agents = [watney, wright] }, []);

        Assert.Equal(FeetOf(alone, "agent:wright"), FeetOf(withWatney, "agent:wright"));
    }
}
