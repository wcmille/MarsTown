using System.Text.Json.Nodes;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US1 sc.4: trash from real worktrees and branches (research R5, FR-007).</summary>
public sealed class Us1TrashTests
{
    [Fact]
    public void A_gone_worktree_an_idle_merged_worktree_and_a_merged_branch_are_trash_and_nothing_else_is() =>
        ScenarioRunner.Run("us1-trash");

    [Fact]
    public void A_worktree_with_a_live_agent_report_and_its_branch_are_not_trash() =>
        ScenarioRunner.Run("us1-trash-live", ScenarioRunner.DeriveParts("trash"));

    [Fact]
    public void Once_the_report_is_30_minutes_old_the_worktree_and_its_merged_branch_are_trash()
    {
        var scenario = ScenarioRunner.Load("us1-trash-live");
        scenario["script"]!.AsArray().Add(new JsonObject { ["step"] = "advance-clock", ["minutes"] = 30 });
        scenario["expected"] = JsonNode.Parse("""
            {"trash":[{"kind":"branch","name":"live-b","reason":"merged"},{"kind":"worktree","name":"live","reason":"merged"}]}
            """);

        var result = ScenarioRunner.Check("us1-trash-live (expired)", scenario, ScenarioRunner.DeriveParts("trash"));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void The_opened_worktree_and_its_branch_and_the_default_branch_worktree_are_not_trash() =>
        ScenarioRunner.Run("us1-trash-opened-worktree", ScenarioRunner.DeriveParts("trash"));

    [Fact]
    public void Without_main_or_master_only_gone_worktrees_are_trash_and_a_warning_says_why() =>
        ScenarioRunner.Run("us1-trash-no-default-branch", ScenarioRunner.DeriveParts("trash", "warnings"));
}
