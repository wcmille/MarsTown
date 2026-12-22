using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T010: the calculator routes the reports with no definition to the anonymous rules (FR-001).</summary>
public sealed class AnonymousCalculatorTests
{
    private const string F004 = PresenceScenario.Feature004;

    [Fact]
    public void An_unnamed_agent_starting_appears_at_the_colony_center_in_the_same_refresh_US1_1()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "general-purpose");

        var row = Assert.Single(s.Calculator().Snapshot().Rows, r => r.Anonymous);
        Assert.Equal("general-purpose", row.Agent);
        Assert.Equal("colony-center", row.Place);
        Assert.Equal(s.PathOf("W1"), row.WorktreePath);
    }

    [Fact]
    public void The_file_reported_in_detail_takes_it_to_the_farm()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "general-purpose", feature: F004, detailJson: """{"file":"src/MarsTown.Scene/TextFit.cs"}""");
        s.Clock.Advance(TimeSpan.FromSeconds(10));

        var row = Assert.Single(s.Calculator().Snapshot().Rows, r => r.Anonymous);
        Assert.Equal("farm", row.Place);
        Assert.Equal("src/MarsTown.Scene/TextFit.cs", row.File);
    }

    [Fact]
    public void Anonymous_rows_follow_the_named_rows_and_the_warning_stays_word_for_word()
    {
        using var s = new PresenceScenario("W1", "W2") { Agents = new(FakeAgentDirectory.Hodor, FakeAgentDirectory.Picard) };
        s.Report("W2", "zeta");
        s.Report("W1", "alpha");
        s.Report("W1", "Commander", kind: "progress");

        var snapshot = s.Calculator().Snapshot();
        Assert.Equal(["Hodor", "Picard", "alpha", "zeta"], snapshot.Rows.Select(r => r.Agent));
        Assert.Equal(["agent-unknown: alpha", "agent-unknown: zeta"], snapshot.Warnings);
    }

    [Fact]
    public void Reserved_names_never_become_anonymous_rows()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "MarsTown", kind: "progress", placeType: "farm");
        s.Report("W1", "watney", kind: "started");

        Assert.DoesNotContain(s.Calculator().Snapshot().Rows, r => r.Anonymous);
    }

    [Fact]
    public void Thirty_unnamed_agents_give_thirty_rows()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        for (var i = 0; i < 30; i++)
        {
            s.Report("W1", $"helper-{i:00}", feature: F004);
        }

        Assert.Equal(30, s.Calculator().Snapshot().Rows.Count(r => r.Anonymous));
    }

    [Fact]
    public void An_unnamed_agent_with_two_instance_ids_gives_two_rows_and_the_snapshot_json_lists_both()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "explore", detailJson: """{"agent_id":"a1"}""");
        s.Report("W1", "explore", detailJson: """{"agent_id":"a2"}""");

        Assert.Equal(["a1", "a2"], s.Calculator().Snapshot().Rows.Where(r => r.Anonymous).Select(r => r.InstanceId));
    }
}
