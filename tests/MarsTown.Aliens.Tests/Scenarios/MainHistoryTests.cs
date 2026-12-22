using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>
/// 009 T065 (US6, FR-025, FR-027): the contributor asks the main-history port about the dead aliens' fix commits and
/// hides the bodies whose fix is on main. A fake port; the store is real; no git runs for the port.
/// </summary>
public sealed class MainHistoryTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly FakeMain main = new();

    public MainHistoryTests()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "001-a"));
        File.WriteAllText(Path.Combine(repo.MainPath, "specs", "001-a", "spec.md"), "# Feature Specification: A\n\n**Status**: Draft\n");
    }

    public void Dispose() => repo.Dispose();

    private sealed class FakeMain : IMainHistory
    {
        public List<string[]> Calls { get; } = [];

        public IReadOnlySet<string>? Answer { get; set; } = new HashSet<string>();

        public Exception? Throws { get; set; }

        public IReadOnlySet<string>? OnMain(IReadOnlyCollection<string> commits)
        {
            Calls.Add([.. commits.Order(StringComparer.Ordinal)]);
            return Throws is null ? Answer : throw Throws;
        }
    }

    private void Report(JsonObject report, string? worktree = null)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(new ColonyStore(RepositoryLocator.Locate(worktree ?? repo.MainPath), clock).Report(report.ToJsonString()));
    }

    private void Killed(string bug, string test, string? commit, string? worktree = null)
    {
        Report(Reports.BugFound(new Bug(bug, Test: test)), worktree);
        Report(Reports.AgentResults(new Result(test, "red")), worktree);
        Report(Reports.AgentResults(new Result(test, "green", Commit: commit)), worktree);
    }

    private JsonObject Colony(IMainHistory? port)
    {
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
        return JsonNode.Parse(ColonyJson.Write(ColonyOpener.Open(repo.MainPath, new StoreReader(store), [new AlienContributor(store, port)])))!.AsObject();
    }

    private static List<string> Shapes(JsonObject colony) =>
        [.. colony["aliens"]!["sites"]![0]!["shapes"]!.AsArray().Select(s => s!["id"]!.GetValue<string>())];

    [Fact]
    public void The_port_is_asked_once_with_the_distinct_fix_commits_of_the_dead_aliens_only()
    {
        Killed("B1", "N.C.A", "aaa1111");
        Killed("B2", "N.C.B", "bbb2222");
        Killed("B3", "N.C.C", "aaa1111");
        Killed("B4", "N.C.D", null);
        Report(Reports.BugFound(new Bug("O1")));

        Colony(main);

        Assert.Equal([["aaa1111", "bbb2222"]], main.Calls);
    }

    [Fact]
    public void A_colony_with_no_fix_commit_never_calls_the_port()
    {
        Killed("B1", "N.C.A", null);
        Report(Reports.BugFound(new Bug("O1")));

        Colony(main);

        Assert.Empty(main.Calls);
    }

    [Fact]
    public void Sc007_the_body_whose_fix_is_on_main_is_not_a_shape_or_an_object_and_the_count_is_unchanged()
    {
        Killed("B1", "N.C.A", "aaa1111");
        Killed("B2", "N.C.B", "bbb2222");
        Report(Reports.BugFound(new Bug("O1")));
        main.Answer = new HashSet<string>(["aaa1111"]);
        var before = Colony(null);

        var colony = Colony(main);

        var kept = Shapes(before).Except(Shapes(colony)).ToList();
        Assert.Single(kept);
        Assert.Equal(2, Shapes(colony).Count);
        Assert.Equal(before["aliens"]!["count"]!.GetValue<int>(), colony["aliens"]!["count"]!.GetValue<int>());
        Assert.Equal(before["aliens"]!["sites"]![0]!["count"]!.GetValue<int>(), colony["aliens"]!["sites"]![0]!["count"]!.GetValue<int>());
        Assert.Equal(Shapes(colony).Select(id => "alien:" + id).Order(StringComparer.Ordinal), colony["objects"]!.AsArray().Where(o => (string)o!["kind"]! == "alien").Select(o => (string)o!["id"]!).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_port_that_answers_null_or_throws_keeps_every_body_adds_no_warning_and_writes_nothing()
    {
        Killed("B1", "N.C.A", "aaa1111");
        Killed("B2", "N.C.B", "bbb2222");
        var events = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock).History(new HistoryFilter()).Rows.Count;
        var expected = Colony(null).ToJsonString();

        main.Answer = null;
        var unreadable = Colony(main);
        main.Throws = new InvalidOperationException("git is gone");
        var thrown = Colony(main);

        Assert.Equal(expected, unreadable.ToJsonString());
        Assert.Equal(expected, thrown.ToJsonString());
        Assert.Equal(events, new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock).History(new HistoryFilter()).Rows.Count);
    }

    [Fact]
    public void Without_a_port_nothing_is_hidden()
    {
        Killed("B1", "N.C.A", "aaa1111");
        Report(Reports.BugFound(new Bug("O1")));

        Assert.Equal(2, Shapes(Colony(null)).Count);
    }

    [Fact]
    public void The_aliens_of_a_second_worktree_are_asked_in_the_same_call()
    {
        var second = repo.AddWorktree("second", "fix-b");
        Killed("B1", "N.C.A", "aaa1111");
        Killed("C1", "N.C.C", "ccc3333", second);

        Colony(main);

        Assert.Equal([["aaa1111", "ccc3333"]], main.Calls);
    }
}
