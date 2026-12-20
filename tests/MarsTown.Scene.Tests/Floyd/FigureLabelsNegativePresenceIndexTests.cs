using System.Reflection;

namespace MarsTown.Scene.Tests.Floyd;

public sealed class FigureLabelsNegativePresenceIndexTests
{
    [Fact]
    public void Negative_presence_index_in_agent_object_id_does_not_throw()
    {
        var agent = new AgentView("Wright", "house:wright", "farm")
        {
            Presence = [new PresenceView("working", "digging", "farm", false, null, null)],
        };
        var view = ColonyView.Empty with { Agents = [agent] };
        var figureLabels = typeof(SceneBuilder).Assembly.GetType("MarsTown.Scene.FigureLabels", throwOnError: true)!;
        var text = figureLabels.GetMethod("Text", BindingFlags.NonPublic | BindingFlags.Static)!;

        var result = text.Invoke(null, ["agent:wright:-1", view]);

        Assert.Equal("Wright · working", result);
    }
}
