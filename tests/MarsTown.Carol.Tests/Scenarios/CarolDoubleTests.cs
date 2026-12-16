using MarsTown.Carol.Tests.Doubles;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T009: the Carol double writes events the store accepts and sweeps with real git.</summary>
public sealed class CarolDoubleTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Its_list_passes_the_store_validator_with_the_fingerprint_and_classes()
    {
        repo.AddWorktree("stale", "stale-b");
        var unmerged = repo.AddWorktree("busy", "busy-b");
        GitFactsTests.Commit(unmerged, "unfinished");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
        var carol = new CarolDouble(repo, clock);

        var listId = carol.MakeList();

        var list = carol.Store.History(new HistoryFilter { Agent = CarolEvents.Carol }).Rows.Single();
        Assert.Equal(listId, list["event_id"]!.GetValue<long>());
        Assert.Equal(CarolEvents.PlaceType, list["place_type"]!.GetValue<string>());
        var detail = list["detail"]!;
        Assert.Equal(carol.Fingerprint(), detail["fingerprint"]!.GetValue<string>());
        Assert.Equal(64, carol.Fingerprint().Length);
        Assert.Equal(
            ["worktree busy ask", "worktree stale remove", "branch old-x remove"],
            detail["items"]!.AsArray().Select(i => $"{i!["kind"]} {i["name"]} {i["class"]}"));
    }

    [Fact]
    public void Its_sweep_removes_only_remove_items_with_their_branches_and_reports_failures()
    {
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
        FixtureRepo.Git(repo.MainPath, "branch", "old-y");
        var carol = new CarolDouble(repo, clock);
        var listId = carol.MakeList();
        carol.FailOn("old-y");

        carol.StartSweep(listId);
        var (removed, failed) = carol.Sweep(listId);

        Assert.Equal(["stale", "old-x"], removed);
        Assert.Equal(["old-y"], failed);
        Assert.Equal(["branch old-y"], carol.Items().Select(i => $"{i.Kind} {i.Name}"));
        Assert.Equal(["started", "done"], carol.Store.History(new HistoryFilter { Agent = CarolEvents.Carol }).Rows.Skip(1).Select(r => r["kind"]!.GetValue<string>()));
    }
}
