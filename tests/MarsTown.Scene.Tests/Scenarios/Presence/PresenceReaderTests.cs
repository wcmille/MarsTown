namespace MarsTown.Scene.Tests.Scenarios.Presence;

/// <summary>The scene reads 005's presence rows from <c>agents[].presence</c> and the time from <c>presence_at</c>; bad rows are skipped.</summary>
public class PresenceReaderTests
{
    [Fact]
    public void Presence_rows_and_their_time_are_read()
    {
        var view = ColonyReader.Read(Fixture.Text("presence.json"));

        Assert.Equal("2026-12-16T10:00:05.000Z", view.PresenceAt);
        var hodor = view.Agents.Single(a => a.Name == "Hodor");
        Assert.Equal(
            [new PresenceView("working", "welding", "construction-site:004-map-ui-shell", true, null, "Hodor") { WorktreePath = "C:/w/1", Branch = "b1" }],
            hodor.Presence);
        var floyd = view.Agents.Single(a => a.Name == "Floyd");
        Assert.Equal(
            [new PresenceView("walking", "walking", null, false, new WalkView("construction-site:005-agent-presence", "house:floyd", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z"), "Floyd") { WorktreePath = "C:/w/2", Branch = "b2" }],
            floyd.Presence);
    }

    [Fact]
    public void Rows_without_a_state_or_animation_are_skipped_and_agents_without_presence_have_none()
    {
        var view = ColonyReader.Read(
            """
            {"model_version":1,"agents":[
              {"name":"Hodor","house":"house:hodor","presence":[{"state":"working"},{"animation":"welding"},7,{"state":"sleeping","animation":"sleeping"}]},
              {"name":"Floyd","house":"house:floyd","presence":"not a list"},
              {"name":"Wright","house":"house:wright"}]}
            """);

        Assert.Equal([new PresenceView("sleeping", "sleeping", null, false, null, null)], view.Agents[0].Presence);
        Assert.Empty(view.Agents[1].Presence);
        Assert.Empty(view.Agents[2].Presence);
        Assert.Null(view.PresenceAt);
    }

    [Fact]
    public void A_walk_without_its_times_is_dropped_and_the_row_kept()
    {
        var view = ColonyReader.Read(
            """{"model_version":1,"agents":[{"name":"Hodor","house":"house:hodor","presence":[{"state":"walking","animation":"walking","walk":{"from":"house:hodor"}}]}]}""");

        Assert.Equal([new PresenceView("walking", "walking", null, false, null, null)], view.Agents[0].Presence);
    }
}
