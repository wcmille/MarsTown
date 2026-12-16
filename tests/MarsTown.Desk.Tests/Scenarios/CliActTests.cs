using System.Text.Json.Nodes;
using MarsTown.Cli;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>Decision of 2026-12-16 (Picard): agents and the commander take the desk actions through <c>marstown act</c>.</summary>
public sealed class CliActTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private (int Exit, JsonObject Answer) Act(JsonObject input)
    {
        var stdout = new StringWriter();
        var exit = MarsTownCommand.Run(["act", "--json", input.ToJsonString(), "--root", fixture.Folder], TextReader.Null, stdout, fixture.Folder, fixture.Clock);
        return (exit, JsonNode.Parse(stdout.ToString())!.AsObject());
    }

    [Fact]
    public void The_commander_approves_a_merge_after_confirming()
    {
        var request = fixture.MergeRequest("hodor/004-map");

        var (askedExit, asked) = Act(new JsonObject { ["action"] = "approve-merge", ["actor"] = "commander", ["request_id"] = request });
        var (exit, done) = Act(new JsonObject { ["action"] = "approve-merge", ["actor"] = "commander", ["request_id"] = request, ["confirmed"] = true });

        Assert.Equal(0, askedExit);
        Assert.Equal("needs_confirmation", (string)asked["status"]!);
        Assert.Contains("hodor/004-map", (string)asked["reason"]!, StringComparison.Ordinal);
        Assert.Equal(0, exit);
        Assert.Equal("done", (string)done["status"]!);
        Assert.Equal("approve", (string)Assert.Single(fixture.Store.PendingActions().Rows)["detail"]!["choice"]!);
    }

    [Fact]
    public void An_agent_asks_and_the_commander_answers()
    {
        var (askExit, asked) = Act(new JsonObject { ["action"] = "ask-question", ["actor"] = "agent", ["agent"] = "Hodor", ["text"] = "which of A or B?" });

        Assert.Equal(0, askExit);
        Assert.Equal("done", (string)asked["status"]!);
        var question = Assert.Single(fixture.Store.OpenQuestions().Rows);
        Assert.Equal("Hodor", (string)question["agent"]!);

        var (exit, answered) = Act(new JsonObject { ["action"] = "answer-question", ["actor"] = "commander", ["question_id"] = question["event_id"]!.GetValue<long>(), ["text"] = "A" });

        Assert.Equal(0, exit);
        Assert.Equal("done", (string)answered["status"]!);
        Assert.Empty(fixture.Store.OpenQuestions().Rows);
    }

    [Theory]
    [InlineData("reject-merge", "reject")]
    [InlineData("defer-merge", "defer")]
    public void The_commander_rejects_or_defers_with_a_reason(string action, string choice)
    {
        var request = fixture.MergeRequest("b");

        var (exit, done) = Act(new JsonObject { ["action"] = action, ["actor"] = "commander", ["request_id"] = request, ["reason"] = "later", ["confirmed"] = true });

        Assert.Equal(0, exit);
        Assert.Equal("done", (string)done["status"]!);
        var decision = Assert.Single(fixture.Store.Decisions().Rows);
        Assert.Equal(choice, (string)decision["detail"]!["choice"]!);
        Assert.Equal("later", (string)decision["message"]!);
    }

    [Fact]
    public void The_commander_moves_a_spec_back_to_Draft()
    {
        fixture.WriteSpec("004-map", "Planned (2026-12-15)");

        var (exit, done) = Act(new JsonObject { ["action"] = "back-to-draft", ["actor"] = "commander", ["feature"] = "004", ["confirmed"] = true });

        Assert.Equal(0, exit);
        Assert.Equal("done", (string)done["status"]!);
        Assert.Contains("**Status**: Draft", File.ReadAllText(fixture.SpecPath("004-map")), StringComparison.Ordinal);
    }

    [Fact]
    public void An_agent_approving_is_refused_with_exit_1_and_records_no_choice()
    {
        var request = fixture.MergeRequest("b");

        var (exit, refused) = Act(new JsonObject { ["action"] = "approve-merge", ["actor"] = "agent", ["agent"] = "Hodor", ["request_id"] = request, ["confirmed"] = true });

        Assert.Equal(1, exit);
        Assert.Equal("refused", (string)refused["status"]!);
        Assert.Empty(fixture.Store.Decisions().Rows);
    }

    [Fact]
    public void A_rejected_desk_action_exits_1_with_its_reason()
    {
        var (exit, rejected) = Act(new JsonObject { ["action"] = "answer-question", ["actor"] = "commander", ["question_id"] = 99, ["text"] = "A" });

        Assert.Equal(1, exit);
        Assert.Equal("rejected", (string)rejected["status"]!);
        Assert.Equal("question 99 is unknown", (string)rejected["reason"]!);
    }

    [Fact]
    public void Missing_input_is_a_tool_error_naming_the_field()
    {
        var (exit, error) = Act(new JsonObject { ["action"] = "ask-question", ["actor"] = "agent", ["text"] = "q" });

        Assert.Equal(2, exit);
        Assert.Contains("'agent'", (string)error["message"]!, StringComparison.Ordinal);
    }
}
