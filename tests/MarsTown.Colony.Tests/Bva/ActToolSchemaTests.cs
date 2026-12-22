using System.Text.Json.Nodes;
using MarsTown.Cli;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Bva;

/// <summary>
/// contracts/marstown-cli.md: <c>marstown tools</c> is "generated from the same list the command dispatches on". The
/// act command also dispatches on the desk's rows, registered after 003's built-in six, with their own input fields.
/// </summary>
public sealed class ActToolSchemaTests
{
    // Boundary: the last rows of the table the act command dispatches on (the desk's rows after 003's six).
    [Theory]
    [InlineData("back-to-draft")]
    [InlineData("ask-question")]
    [InlineData("defer-merge")]
    public void The_act_tool_enum_names_the_desk_actions_that_act_accepts(string action)
    {
        Assert.Contains($"`{action}`", Run("--help"), StringComparison.Ordinal);
        Assert.Contains(action, Properties()["action"]!["enum"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    // The act input fields the desk's handlers read (DeskActHandlers): an agent's name, the ids, a reason and the confirmation.
    [Theory]
    [InlineData("agent", "string")]
    [InlineData("question_id", "integer")]
    [InlineData("request_id", "integer")]
    [InlineData("reason", "string")]
    [InlineData("confirmed", "boolean")]
    public void The_act_tool_schema_has_the_desk_input_fields(string field, string type) =>
        Assert.Equal(type, Properties()[field]?["type"]?.GetValue<string>());

    private static JsonObject Properties() =>
        JsonNode.Parse(Run("tools"))!["tools"]!.AsArray().Single(t => t!["name"]!.GetValue<string>() == "act")!["inputSchema"]!["properties"]!.AsObject();

    private static string Run(params string[] args)
    {
        using var output = new StringWriter();
        MarsTownCommand.Run(args, new StringReader(string.Empty), output, Directory.GetCurrentDirectory(), new TestClock());
        return output.ToString();
    }
}
