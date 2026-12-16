using System.Text.Json.Nodes;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US1 sc.4: trash from real worktrees and branches (research R5 as refined by 010 research R2, FR-007).</summary>
public sealed class Us1TrashTests
{
    [Fact]
    public void Every_linked_worktree_and_every_branch_not_checked_out_is_trash_but_main_is_not() =>
        ScenarioRunner.Run("us1-trash");

    [Fact]
    public void A_worktree_with_a_live_agent_report_is_still_trash_and_its_branch_counts_with_it() =>
        ScenarioRunner.Run("us1-trash-live", ScenarioRunner.DeriveParts("trash"));

    [Fact]
    public void Once_the_report_is_30_minutes_old_the_trash_is_the_same()
    {
        var scenario = ScenarioRunner.Load("us1-trash-live");
        scenario["script"]!.AsArray().Add(new JsonObject { ["step"] = "advance-clock", ["minutes"] = 30 });
        scenario["expected"] = JsonNode.Parse("""
            {"trash":[{"kind":"worktree","name":"live","reason":"merged"}]}
            """);

        var result = ScenarioRunner.Check("us1-trash-live (expired)", scenario, ScenarioRunner.DeriveParts("trash"));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void The_opened_linked_worktree_is_trash_and_the_main_worktree_is_not() =>
        ScenarioRunner.Run("us1-trash-opened-worktree", ScenarioRunner.DeriveParts("trash"));

    [Fact]
    public void Without_main_or_master_only_gone_worktrees_are_trash_and_a_warning_says_why() =>
        ScenarioRunner.Run("us1-trash-no-default-branch", ScenarioRunner.DeriveParts("trash", "warnings"));
}
