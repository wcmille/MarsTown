using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>T009: the <c>aliens</c> section and the <c>alien</c> objects in 003's colony JSON (contracts/aliens-colony-json.md).</summary>
public sealed class ContributorTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public ContributorTests()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "001-a"));
        File.WriteAllText(Path.Combine(repo.MainPath, "specs", "001-a", "spec.md"), "# Feature Specification: A\n\n**Status**: Draft\n");
    }

    public void Dispose() => repo.Dispose();

    private ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    private long Report(JsonObject report)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        return ((ReportStored)Store.Report(report.ToJsonString())).EventId;
    }

    private JsonObject Colony(bool withContributor = true)
    {
        var store = Store;
        var model = withContributor
            ? ColonyOpener.Open(repo.MainPath, new StoreReader(store), [new AlienContributor(store)])
            : ColonyOpener.Open(repo.MainPath, new StoreReader(store));
        return JsonNode.Parse(ColonyJson.Write(model))!.AsObject();
    }

    private string Worktree => Store.Repository.WorktreePath;

    [Fact]
    public void After_a_report_of_3_bugs_the_colony_has_the_aliens_section_and_3_alien_objects_at_the_site()
    {
        Report(Reports.Started());
        var bugs = Report(Reports.BugFound(new Bug("B1"), new Bug("B2"), new Bug("B3")));

        var colony = Colony();

        var shapes = new JsonArray([.. Enumerable.Range(0, 3).Select(i => (JsonNode)new JsonObject
        {
            ["id"] = $"{bugs}-{2 - i}",
            ["state"] = "open",
            ["posture"] = "upright",
            ["stale"] = false,
            ["source"] = "floyd_report",
            ["worktree"] = Worktree,
            ["branch"] = "main",
            ["slot"] = i,
            ["priority"] = "unknown",
        })]);
        JsonAssert.Equal(
            new JsonObject
            {
                ["count"] = 3,
                ["open_wounded"] = 3,
                ["stale"] = false,
                ["hidden_sites"] = 0,
                ["hidden_open_wounded"] = 0,
                ["sites"] = new JsonArray(new JsonObject
                {
                    ["index"] = 0,
                    ["worktree"] = Worktree,
                    ["branch"] = "main",
                    ["floyd"] = "at_site",
                    ["count"] = 3,
                    ["open_wounded"] = 3,
                    ["stale"] = false,
                    ["shapes"] = shapes,
                }),
                ["tracked_tests"] = new JsonArray(),
            }.ToJsonString(),
            colony["aliens"]);
        var aliens = colony["objects"]!.AsArray().Where(o => (string)o!["kind"]! == "alien").ToList();
        Assert.Equal(
            [$"alien:{bugs}-0", $"alien:{bugs}-1", $"alien:{bugs}-2"],
            aliens.Select(o => (string)o!["id"]!).Order(StringComparer.Ordinal));
        Assert.All(aliens, o => Assert.Equal("alien-attack-site", (string)o!["place"]!));
        Assert.All(aliens, o => Assert.Equal(((string)o!["id"]!)["alien:".Length..], (string)o!["label"]!));
    }

    [Fact]
    public void With_no_alien_and_Floyd_home_the_key_is_absent_and_the_colony_is_the_one_without_the_contributor()
    {
        Report(Reports.Started("Hodor"));

        var colony = Colony();

        Assert.False(colony.ContainsKey("aliens"));
        Assert.Equal(Colony(withContributor: false).ToJsonString(), colony.ToJsonString());
    }

    [Fact]
    public void With_Floyd_hunting_and_no_alien_the_key_is_there_with_no_shapes()
    {
        Report(Reports.Started());

        var aliens = Colony()["aliens"];

        JsonAssert.Equal(
            $$"""
            {"count":0,"open_wounded":0,"stale":false,"hidden_sites":0,"hidden_open_wounded":0,
             "sites":[{"index":0,"worktree":"{{Worktree.Replace("\\", "\\\\", StringComparison.Ordinal)}}","branch":"main","floyd":"hunting","count":0,"open_wounded":0,"stale":false,"shapes":[]}],
             "tracked_tests":[]}
            """,
            aliens);
    }

    [Fact]
    public void Twenty_bugs_give_twelve_shapes_and_objects_and_the_count_20()
    {
        Report(Reports.BugFound([.. Enumerable.Range(0, 20).Select(i => new Bug($"B{i}"))]));

        var colony = Colony();

        Assert.Equal(20, colony["aliens"]!["count"]!.GetValue<int>());
        Assert.Equal(20, colony["aliens"]!["open_wounded"]!.GetValue<int>());
        Assert.Equal(12, colony["aliens"]!["sites"]![0]!["shapes"]!.AsArray().Count);
        Assert.Equal(12, colony["objects"]!.AsArray().Count(o => (string)o!["kind"]! == "alien"));
    }

    private void ReportFrom(string worktreePath, JsonObject report)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(new ColonyStore(RepositoryLocator.Locate(worktreePath), clock).Report(report.ToJsonString()));
    }

    [Fact]
    public void Us5_two_worktrees_give_two_sites_in_path_order_with_their_own_counts_and_objects_for_both()
    {
        var w2 = repo.AddWorktree("w2", "b2");
        ReportFrom(w2, Reports.BugFound(new Bug("A1"), new Bug("A2")));
        ReportFrom(repo.MainPath, Reports.BugFound(new Bug("B1"), new Bug("B2"), new Bug("B3")));

        var colony = Colony();

        var sites = colony["aliens"]!["sites"]!.AsArray();
        var expected = new[] { (Path: Worktree, Count: 3), (Path: RepositoryLocator.Locate(w2).WorktreePath, Count: 2) }
            .OrderBy(s => s.Path, StringComparer.Ordinal).ToList();
        Assert.Equal(expected.Select((s, i) => (i, s.Path, s.Count)), sites.Select(s => (s!["index"]!.GetValue<int>(), s["worktree"]!.GetValue<string>(), s["count"]!.GetValue<int>())));
        Assert.Equal(5, colony["aliens"]!["count"]!.GetValue<int>());
        Assert.Equal(5, colony["objects"]!.AsArray().Count(o => (string)o!["kind"]! == "alien"));
    }

    [Fact]
    public void Us5_seven_worktrees_give_six_sites_and_one_hidden()
    {
        for (var i = 0; i < 7; i++)
        {
            ReportFrom(repo.AddWorktree($"w{i}", $"b{i}"), Reports.BugFound(new Bug("A1")));
        }

        var aliens = Colony()["aliens"]!;

        Assert.Equal(6, aliens["sites"]!.AsArray().Count);
        Assert.Equal((1, 1, 7), (aliens["hidden_sites"]!.GetValue<int>(), aliens["hidden_open_wounded"]!.GetValue<int>(), aliens["count"]!.GetValue<int>()));
    }
    [Fact]
    public void A_store_that_cannot_be_read_adds_nothing_and_no_warning()
    {
        Report(Reports.BugFound(new Bug("B1")));
        var path = Store.Repository.DatabasePath;
        foreach (var side in new[] { path + "-wal", path + "-shm" }.Where(File.Exists))
        {
            File.Delete(side);
        }

        File.WriteAllText(path, "this is not a SQLite database, it is plain text that is long enough to be read as a header....");

        var colony = Colony();

        Assert.False(colony.ContainsKey("aliens"));
        Assert.DoesNotContain(colony["warnings"]!.AsArray(), w => (string?)w!["subject"] == "aliens");
    }

    [Fact]
    public void The_contributor_writes_nothing_to_the_store()
    {
        Report(Reports.Started());
        Report(Reports.BugFound(new Bug("B1")));
        var before = Store.History(new HistoryFilter()).Rows.Count;

        Colony();
        Colony();

        Assert.Equal(before, Store.History(new HistoryFilter()).Rows.Count);
    }
}
