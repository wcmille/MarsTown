using MarsTown.Carol.Tests.Doubles;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T040: names, reasons and messages that look like commands or SQL are shown as text and cause no action.</summary>
public sealed class DataOnlyTests : IDisposable
{
    private const string Sql = "'; DROP TABLE events; --";
    private const string Command = "$(git push --force) && rm -rf /";

    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Text_that_reads_like_sql_or_a_command_is_shown_verbatim_and_changes_nothing()
    {
        const string branch = "x$(whoami)';DROP-TABLE";
        FixtureRepo.Git(repo.MainPath, "branch", branch);
        var carol = new CarolDouble(repo, clock);
        var listId = carol.MakeList(new ListedItem("branch", branch, "remove", Sql + " " + Command));
        Assert.Equal(ApprovalOutcome.Recorded, ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, false).Outcome);
        carol.FailOn(branch);
        carol.StartSweep(listId);
        carol.Sweep(listId);
        var events = carol.Store.History(new HistoryFilter()).Rows.Count;
        var refs = FixtureRepo.Git(repo.MainPath, "for-each-ref", "refs/heads");

        var view = TrashSection.Build(repo.MainPath, carol.Store, clock);
        var refused = ApprovalService.Approve(repo.MainPath, carol.Store, Command, listId, false);

        var item = Assert.Single(view.Items);
        Assert.Equal(branch, item.Entry.Name);
        Assert.Equal(Sql + " " + Command, item.ClassReason);
        Assert.Equal(branch, view.ToJson()["trash"]![0]!["name"]!.GetValue<string>());
        Assert.Contains($"Carol could not remove {branch}: git refused the removal", view.Ticker);
        Assert.Equal($"Watney declines: {Command} may not approve Carol's list", refused.Message);
        Assert.Equal(events, carol.Store.History(new HistoryFilter()).Rows.Count);
        Assert.Equal(refs, FixtureRepo.Git(repo.MainPath, "for-each-ref", "refs/heads"));
    }
}
