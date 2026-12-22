using MarsTown.Aliens.Tests.Harness;
using MarsTown.Store;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>
/// The MarsTown hook lowercases the agent name, so the store holds <c>floyd</c> as well as <c>Floyd</c>; agent
/// names match without regard to case wherever the colony reads an agent's events by name (spec 009 FR-019, FR-021).
/// </summary>
public sealed class AgentNameCaseTests
{
    [Fact]
    public void A_lowercase_floyd_started_in_a_worktree_with_no_aliens_lists_a_site_with_Floyd_hunting()
    {
        var events = new EventScript();
        events.Add(Reports.Started("floyd"), W1);

        var site = Assert.Single(events.Project().Sites);

        Assert.Equal(FloydState.Hunting, site.Floyd);
    }

    [Fact]
    public void A_lowercase_floyd_done_sends_Floyd_home_and_a_lowercase_bug_found_puts_him_at_the_site()
    {
        var events = new EventScript();
        events.Add(Reports.Started("floyd"), W1);
        events.Add(Reports.BugFound(new Bug("B1"), new Bug("B2")), W1);
        Assert.Equal(FloydState.AtSite, events.Project().FloydOf(W1.WorktreePath));

        events.Add(Reports.Done("floyd"), W1);

        Assert.Equal(FloydState.Home, events.Project().FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void The_store_reader_reads_the_started_and_done_of_a_lowercase_floyd()
    {
        using var s = new AlienStore();
        var started = s.Report(Reports.Started("floyd"));
        var done = s.Report(Reports.Done("FLOYD"));

        var rows = StoreEventReader.Read(s.Store());

        Assert.Equal([started, done], rows.Select(r => r.Id));
    }
}
