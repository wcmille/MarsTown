namespace MarsTown.Scene.Tests.Floyd;

public sealed class HoverNegativePresenceIndexTests
{
    [Fact]
    public void Negative_presence_index_in_agent_object_id_returns_null_instead_of_throwing()
    {
        var agent = new AgentView("Wright", "house:wright", "farm")
        {
            Presence = [new PresenceView("working", "digging", "farm", false, null, null)],
        };
        var view = ColonyView.Empty with { Agents = [agent] };
        var poly = new PolygonPrimitive(
            "agent:Wright:-1",
            "agent",
            "body",
            [new Point2(0, 0), new Point2(20, 0), new Point2(20, 20), new Point2(0, 20)],
            Fill.Solid,
            new Rgba(0, 0, 0),
            new Rgba(0, 0, 0),
            false);
        var scene = new Scene(100, 100, [poly], null);

        Assert.Null(Hover.At(scene, view, new Point2(10, 10)));
    }
}
