using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>
/// 018 T005 (US2, FR-001, FR-006): each alien carries the priority Floyd gave its bug: 1 high, 2 medium, 3 low; none or
/// anything else is unknown. The latest report that gives a priority wins; a report with none leaves it.
/// </summary>
public sealed class ProjectorPriorityTests
{
    private readonly EventScript events = new();

    [Fact]
    public void Bugs_of_priority_1_2_3_and_none_give_high_medium_low_and_unknown()
    {
        events.Add(Reports.BugFound(new Bug("B1", Priority: 1), new Bug("B2", Priority: 2), new Bug("B3", Priority: 3), new Bug("B4")));

        var aliens = events.Project().Aliens;

        Assert.Equal(
            [AlienPriority.High, AlienPriority.Medium, AlienPriority.Low, AlienPriority.Unknown],
            aliens.Select(a => a.Priority));
    }

    public static TheoryData<string> BadValues => new() { "0", "4", "1.5", "1.0", "2e0", "-1", "\"high\"", "\"1\"", "true", "null", "[1]", "{}" };

    [Theory]
    [MemberData(nameof(BadValues))]
    public void A_bad_priority_reads_unknown_without_an_error(string json)
    {
        var report = Reports.BugFound(new Bug("B1"));
        report["detail"]!["bugs"]![0]!["priority"] = JsonNode.Parse(json);
        events.Add(report);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienPriority.Unknown, AlienState.Open), (alien.Priority, alien.State));
    }

    [Fact]
    public void A_version_1_bug_found_with_a_priority_still_makes_no_alien_and_no_error()
    {
        var report = Reports.BugFoundV1(withDetail: true);
        report["detail"]!["bugs"]![0]!["priority"] = "urgent";
        events.Add(report);

        Assert.Empty(events.Project().Aliens);
    }

    [Fact]
    public void A_later_report_naming_the_test_of_a_fighting_alien_replaces_its_priority_and_keeps_its_state()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.T", Priority: 3)));
        events.Add(Reports.AgentResults(new Result("N.C.T", "red")));
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.T", Priority: 1)));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienPriority.High, AlienState.Wounded), (alien.Priority, alien.State));
        Assert.Equal([AlienState.Open, AlienState.Wounded], alien.History.Select(h => h.State));
    }

    [Fact]
    public void A_later_report_with_no_priority_leaves_the_priority()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.T", Priority: 1)));
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.T")));

        Assert.Equal(AlienPriority.High, Assert.Single(events.Project().Aliens).Priority);
    }

    [Fact]
    public void A_later_report_with_a_bad_priority_leaves_the_priority()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.T", Priority: 3)));
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.T", Priority: 9)));

        Assert.Equal(AlienPriority.Low, Assert.Single(events.Project().Aliens).Priority);
    }

    [Fact]
    public void A_failing_test_alien_is_unknown()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Fails", "red")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienSource.FailingTest, AlienPriority.Unknown), (alien.Source, alien.Priority));
    }

    [Fact]
    public void A_report_written_before_triage_gives_unknown()
    {
        events.Add(Reports.BugFound(new Bug("B1"), new Bug("B2", Test: "N.C.T")), W2);

        Assert.All(events.Project().Aliens, a => Assert.Equal(AlienPriority.Unknown, a.Priority));
    }

    [Fact]
    public void A_dead_alien_keeps_its_priority()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.T", Priority: 1)));
        events.Add(Reports.AgentResults(new Result("N.C.T", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.T", "green", Commit: "abc1234")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienPriority.High, AlienState.Dead), (alien.Priority, alien.State));
    }
}
