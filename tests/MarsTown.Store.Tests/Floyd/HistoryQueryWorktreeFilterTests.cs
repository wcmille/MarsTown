using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Floyd;

public sealed class HistoryQueryWorktreeFilterTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_worktree_filter_does_not_throw_and_returns_all_rows(string worktree)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: "002-colony-store"));

        var result = s.Query("W1", q => q.History(new HistoryFilter { Worktree = worktree }));

        Assert.Single(result["rows"]!.AsArray());
    }
}
