using System.Text.Json.Nodes;
using MarsTown.Colony.Model;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// Feature 014 T008 (spec US1.4, research R13): several Wrights at the farm, told apart by worktree. One row per
/// worktree, ordered by worktree path whatever order the reports came in, each at the farm and labeled with its
/// branch. Characterization of 005's snapshot.
/// </summary>
public sealed class SeveralWrightsTests
{
    private static readonly AgentDefinition Wright = new("Wright", "house:Wright", ["farm", "architecture-place"]);
    private static readonly ColonyModel NoColony = new([], [], [], [], [], [], [], []);

    private static JsonArray Rows(PresenceScenario s) =>
        new PresenceCalculator(s.Script.Store("main"), new FakeAgentDirectory(Wright), new ColonyPlaceDirectory(NoColony), s.Clock)
            .Snapshot().ToJson()["rows"]!.AsArray();

    private static PresenceScenario WrightsIn(params string[] worktrees)
    {
        var s = new PresenceScenario(worktrees);
        foreach (var worktree in worktrees.Reverse())
        {
            s.Report(worktree, "Wright", kind: "progress", placeType: "farm");
        }

        return s;
    }

    private static List<string> Ordered(PresenceScenario s, IEnumerable<string> worktrees) =>
        [.. worktrees.Select(s.PathOf).Order(StringComparer.Ordinal)];

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void Each_worktree_gives_one_Wright_row_at_the_farm_in_path_order_labeled_by_branch(int count)
    {
        var worktrees = Enumerable.Range(1, count).Select(i => $"W{i}").ToArray();
        using var s = WrightsIn(worktrees);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var rows = Rows(s);

        Assert.Equal(Ordered(s, worktrees), rows.Select(r => (string)r!["worktree_path"]!));
        Assert.All(rows, r => Assert.Equal(("working", "farm"), ((string?)r!["state"], (string?)r["place"])));
        Assert.All(rows, r => Assert.Equal($"Wright ({(string)r!["branch"]!})", (string?)r["label"]));
    }

    [Fact]
    public void A_Wright_whose_report_expired_walks_home_from_the_farm_and_then_sleeps_in_its_house_while_the_others_stay()
    {
        using var s = WrightsIn("W1", "W2", "W3");
        s.Clock.Advance(TimeSpan.FromMinutes(20));
        s.Report("W1", "Wright", kind: "progress", placeType: "farm");
        s.Report("W3", "Wright", kind: "progress", placeType: "farm");
        s.Clock.Advance(TimeSpan.FromMinutes(10));

        var rows = Rows(s);
        Assert.Equal(
            [("b1", "working"), ("b2", "walking"), ("b3", "working")],
            rows.Select(r => ((string)r!["branch"]!, (string)r["state"]!)));
        s.Expect("""{"from":"farm","to":"house:Wright","started_at":"2026-12-16T10:30:00.000Z","ends_at":"2026-12-16T10:30:10.000Z","reason":"expiry"}""", rows[1]!["walk"]);

        s.Clock.Advance(TimeSpan.FromSeconds(10));
        // Spec 005 FR-020 (D2): the worktree that walked home keeps a sleeping row while the others work.
        rows = Rows(s);
        Assert.Equal(["Wright (b1)", "Wright (b2)", "Wright (b3)"], rows.Select(r => (string)r!["label"]!));
        Assert.Equal([("farm", "working"), (null, "sleeping"), ("farm", "working")], rows.Select(r => ((string?)r!["place"], (string)r["state"]!)));
    }
}
