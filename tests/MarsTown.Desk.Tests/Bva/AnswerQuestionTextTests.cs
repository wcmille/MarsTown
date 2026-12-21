using System.Text.Json.Nodes;
using MarsTown.Cli;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Bva;

public sealed class AnswerQuestionTextTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    // Boundary: the empty (whitespace-only) answer text. answer-question takes a required `text`
    // (contracts/desk-actions.md), as ask-question does, which rejects blank text; a blank answer must not close
    // the question.
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void An_answer_with_blank_text_is_rejected_and_the_question_stays_open(string text)
    {
        var question = fixture.Question("Hodor", "which of A or B?");
        var before = fixture.Events().Count;

        var result = fixture.Actions().AnswerQuestion(DeskActor.Commander, question, text);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal(before, fixture.Events().Count);
    }

    // Boundary: the `text` field absent from the act input. Like ask-question's missing `text` or an agent's missing
    // `agent`, a missing required field is a tool error naming it (exit 2), not an empty answer.
    [Fact]
    public void Answer_question_through_act_without_text_is_a_tool_error_naming_the_field()
    {
        var question = fixture.Question("Hodor", "which of A or B?");
        var input = new JsonObject { ["action"] = "answer-question", ["actor"] = "commander", ["question_id"] = question };
        var stdout = new StringWriter();

        var exit = MarsTownCommand.Run(["act", "--json", input.ToJsonString(), "--root", fixture.Folder], TextReader.Null, stdout, fixture.Folder, fixture.Clock);

        Assert.Equal(2, exit);
        Assert.Contains("'text'", (string)JsonNode.Parse(stdout.ToString())!["message"]!, StringComparison.Ordinal);
    }
}
