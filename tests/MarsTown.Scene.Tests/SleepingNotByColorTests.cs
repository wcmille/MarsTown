namespace MarsTown.Scene.Tests;

/// <summary>
/// Spec 005 FR-021 (task T043): with colors and positions removed, a house with a sleeper inside differs from a closed
/// house (the dashed open roof line, the floor and the zZZ text), and the sleeper differs from a figure walking home.
/// </summary>
public sealed class SleepingNotByColorTests
{
    private static string Signature(Scene scene, string objectId) => string.Join(
        ';',
        scene.Primitives.Where(p => p.ObjectId == objectId && p.Part is not ("label" or "label_box")).Select(p => p switch
        {
            PolygonPrimitive polygon => $"polygon {polygon.Part} {polygon.Fill} {polygon.Dashed} {polygon.Points.Count}",
            LinePrimitive line => $"line {line.Part} {line.Dashed} {line.Faint}",
            TextPrimitive text => $"text {text.Part} {text.Text}",
            _ => p.Part,
        }));

    private static Scene With(params PresenceView[] rows) => SceneBuilder.Build(ColonyView.Empty with
    {
        Agents = [new AgentView("Hodor", "house:hodor", null) { Presence = [.. rows] }],
        PresenceAt = "2026-12-16T10:00:10.000Z",
    });

    private static readonly PresenceView Sleeping = new("sleeping", "sleeping", null, false, null, null);

    private static readonly PresenceView WalkedHome =
        new("walking", "walking", null, false, new WalkView("farm", "house:hodor", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z"), null);

    [Fact]
    public void A_house_with_a_sleeper_differs_from_a_closed_house_without_color()
    {
        var open = Signature(With(Sleeping), "house:hodor");
        var closed = Signature(With(WalkedHome), "house:hodor");

        Assert.NotEqual(closed, open);
        Assert.Contains("polygon cutaway Outline True", open, StringComparison.Ordinal);
        Assert.DoesNotContain("polygon roof", open, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sleeper_differs_from_a_figure_at_the_door_without_color_and_its_tag_is_text()
    {
        var asleep = Signature(With(Sleeping), "agent:hodor");

        Assert.NotEqual(Signature(With(WalkedHome), "agent:hodor"), asleep);
        Assert.Contains("text state_tag zZZ", asleep, StringComparison.Ordinal);
    }
}
