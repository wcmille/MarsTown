using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T005: which reports are anonymous agents, and how they are grouped (FR-001, D1).</summary>
public sealed class AnonymousAgentsTests
{
    [Theory]
    [InlineData("Commander")]
    [InlineData("watney")]
    [InlineData(" STATUSSYNC ")]
    [InlineData("MarsTown")]
    public void A_reserved_name_in_any_case_is_never_anonymous(string name) =>
        Assert.Empty(AnonymousAgents.Groups([Anon.Report(name)]));

    [Fact]
    public void A_named_agent_in_another_case_is_not_anonymous_when_the_directory_finds_it()
    {
        // The calculator passes only the reports its agent directory does not find (005, Floyd's fixes: names ignore case).
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "HODOR", feature: PresenceScenario.Feature004);
        Assert.DoesNotContain(s.Calculator().Snapshot().Rows, r => r.Anonymous);
    }

    [Fact]
    public void Reports_group_by_worktree_ignoring_case_and_by_name_ignoring_case()
    {
        var groups = AnonymousAgents.Groups(
        [
            Anon.Report("general-purpose", worktree: "C:/R/W1"),
            Anon.Report("General-Purpose", worktree: "c:/r/w1"),
            Anon.Report("general-purpose", worktree: "C:/R/W2"),
            Anon.Report("Explore", worktree: "C:/R/W1"),
        ]);

        Assert.Equal(3, groups.Count);
        Assert.Equal(2, groups.Single(g => g.Name == "general-purpose" && g.Reports[0].WorktreePath == "C:/R/W1").Reports.Count);
    }

    [Fact]
    public void Without_an_instance_id_two_reports_of_one_name_in_one_worktree_are_one_agent()
    {
        var groups = AnonymousAgents.Groups([Anon.Report("explore"), Anon.Report("explore")]);
        Assert.Single(groups);
    }

    [Fact]
    public void With_different_instance_ids_they_are_two_agents_D1()
    {
        var groups = AnonymousAgents.Groups([Anon.Report("explore", instanceId: "a1"), Anon.Report("explore", instanceId: "a2"), Anon.Report("explore", instanceId: "a1")]);
        Assert.Equal(2, groups.Count);
        Assert.Equal(["a1", "a2"], groups.Select(g => g.InstanceId));
    }

    [Fact]
    public void The_name_anonymous_is_an_agent_with_no_name_displayed_Anonymous()
    {
        var group = Assert.Single(AnonymousAgents.Groups([Anon.Report(" Anonymous ")]));
        Assert.Equal(AnonymousAgents.NoName, group.Name);
        Assert.Equal(AnonymousAgents.Display, group.Display);
    }

    [Fact]
    public void The_display_name_is_the_latest_report_name_trimmed()
    {
        var group = Assert.Single(AnonymousAgents.Groups([Anon.Report("explore"), Anon.Report(" Explore ")]));
        Assert.Equal("explore", group.Name);
        Assert.Equal("Explore", group.Display);
    }

    [Fact]
    public void Groups_come_in_farm_order_no_worktree_path_first_then_path_ordinal_then_name_then_instance()
    {
        var groups = AnonymousAgents.Groups(
        [
            Anon.Report("zeta", worktree: "C:/B"),
            Anon.Report("alpha", worktree: "C:/B"),
            Anon.Report("beta", worktree: "C:/A"),
            Anon.Report("alpha", worktree: "C:/B", instanceId: "x"),
        ]);

        Assert.Equal(["beta", "alpha", "alpha", "zeta"], groups.Select(g => g.Name));
        Assert.Equal([null, null, "x", null], groups.Select(g => g.InstanceId));
    }
}

/// <summary>Reports of unnamed agents for the 017 tests, built directly as the store would read them back.</summary>
internal static class Anon
{
    public static readonly DateTimeOffset T0 = new(2026, 12, 22, 7, 0, 0, TimeSpan.Zero);
    private static long next = 1;

    public static StoredReport Report(
        string name = "general-purpose",
        string kind = "started",
        DateTimeOffset? at = null,
        string worktree = "C:/R/W1",
        string? feature = null,
        string? file = null,
        string? instanceId = null,
        bool typedRequest = false) =>
        new(Interlocked.Increment(ref next), at ?? T0, worktree, "b1", name, kind, feature, null, typedRequest) { File = file, InstanceId = instanceId };
}
