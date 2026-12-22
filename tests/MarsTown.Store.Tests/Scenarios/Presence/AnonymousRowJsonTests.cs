using System.Text.Json.Nodes;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// 017 T004: a presence row's anonymous fields are written only when set, so a named row's JSON is as before (the
/// whole-snapshot comparisons of the 005 scenarios, for example <c>ArrivalScenarios</c>, are the pin).
/// </summary>
public sealed class AnonymousRowJsonTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 22, 7, 0, 0, TimeSpan.Zero);

    private static PresenceRow Named() =>
        new("Hodor", "C:/r", "b1", AgentState.Working, "farm", AtHouse: false, InsideBuilding: false, null, At, Live: true, null, "Hodor");

    [Fact]
    public void A_named_row_has_exactly_the_005_keys()
    {
        var keys = Named().ToJson().Select(p => p.Key);
        Assert.Equal(
            ["agent", "worktree_path", "branch", "state", "animation", "place", "at_house", "inside_building", "walk", "since", "live", "note", "label"],
            keys);
    }

    [Fact]
    public void An_anonymous_row_adds_anonymous_name_file_and_agent_id()
    {
        var row = Named() with { Agent = "general-purpose", Label = "General-Purpose", Anonymous = true, File = "src/A.cs", InstanceId = "a1" };
        var json = row.ToJson();
        Assert.True((bool)json["anonymous"]!);
        Assert.Equal("General-Purpose", (string?)json["name"]);
        Assert.Equal("src/A.cs", (string?)json["file"]);
        Assert.Equal("a1", (string?)json["agent_id"]);
    }

    [Fact]
    public void An_anonymous_row_with_no_name_has_a_null_name_and_no_file_or_agent_id_keys()
    {
        var row = Named() with { Agent = AnonymousAgents.NoName, Label = AnonymousAgents.Display, Anonymous = true };
        var json = row.ToJson();
        Assert.True(json.ContainsKey("name"));
        Assert.Null((string?)json["name"]);
        Assert.False(json.ContainsKey("file"));
        Assert.False(json.ContainsKey("agent_id"));
    }

    [Fact]
    public void A_walk_between_plots_writes_the_files_of_its_ends_only_when_set()
    {
        var plain = new Walk("farm", "colony-center", At, At.AddSeconds(10), WalkReason.Done);
        Assert.False(((JsonObject)(Named() with { Walk = plain }).ToJson()["walk"]!).ContainsKey("from_file"));

        var plots = plain with { FromFile = "src/A.cs", ToFile = "src/B.cs" };
        var walk = (Named() with { Walk = plots }).ToJson()["walk"]!;
        Assert.Equal("src/A.cs", (string?)walk["from_file"]);
        Assert.Equal("src/B.cs", (string?)walk["to_file"]);
    }
}
