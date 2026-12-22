using System.Reflection;

namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins how a figure's object id (<c>agent:Name[:row]</c>) names its agent and presence row in the figure label and in
/// the hover text, so both can share the parsing: the name is matched ignoring case, a row index counts only when it is
/// a whole number in range, and otherwise the label falls back to the first row while the hover needs exactly one.
/// </summary>
public sealed class FigureIdPinTests
{
    private static readonly ColonyView View = ColonyView.Empty with
    {
        Agents =
        [
            new AgentView("Wright", "house:wright", "farm")
            {
                Presence =
                [
                    new PresenceView("first", "sleeping", "house:wright", false, null, null) { WorktreePath = "/w1", Branch = "b1" },
                    new PresenceView("second", "sleeping", "house:wright", false, null, null) { WorktreePath = "/w2", Branch = "b2" },
                ],
            },
            new AgentView("Hodor", "house:hodor", null) { Presence = [new PresenceView("resting", "sleeping", "house:hodor", false, null, null)] },
            new AgentView("Zed", "house:zed", null),
        ],
    };

    private static string? Call(Type type, string method, params object[] args) =>
        (string?)type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args);

    [Theory]
    [InlineData("agent:Wright:0", "Wright · first")]
    [InlineData("agent:wright:1", "Wright · second")]
    [InlineData("agent:WRIGHT: 1", "Wright · second")]
    [InlineData("agent:wright", "Wright · first")]
    [InlineData("agent:wright:2", "Wright · first")]
    [InlineData("agent:wright:-1", "Wright · first")]
    [InlineData("agent:wright:x", "Wright · first")]
    [InlineData("agent:wright:1:extra", "Wright · second")]
    [InlineData("agent:zed:0", "Zed")]
    [InlineData("agent:nobody:0", "nobody")]
    [InlineData("agent:", "")]
    [InlineData("agent", "agent")]
    public void The_figure_label_names_the_indexed_row_or_else_the_first(string objectId, string text)
    {
        var labels = typeof(SceneBuilder).Assembly.GetType("MarsTown.Scene.FigureLabels", throwOnError: true)!;

        Assert.Equal(text, Call(labels, "Text", objectId, View));
    }

    [Theory]
    [InlineData("agent:Wright:0", "Wright · b1 · /w1")]
    [InlineData("agent:wright:1", "Wright · b2 · /w2")]
    [InlineData("agent:WRIGHT: 1", "Wright · b2 · /w2")]
    [InlineData("agent:wright:1:extra", "Wright · b2 · /w2")]
    [InlineData("agent:wright", null)]
    [InlineData("agent:wright:2", null)]
    [InlineData("agent:wright:-1", null)]
    [InlineData("agent:wright:x", null)]
    [InlineData("agent:hodor", "Hodor · asleep")]
    [InlineData("agent:hodor:3", "Hodor · asleep")]
    [InlineData("agent:zed", null)]
    [InlineData("agent:nobody:0", null)]
    [InlineData("agent:", null)]
    [InlineData("agent", null)]
    public void The_hover_names_the_indexed_row_or_else_the_only_one(string objectId, string? text)
    {
        Assert.Equal(text, Call(typeof(Hover), "Figure", View, objectId));
    }
}
