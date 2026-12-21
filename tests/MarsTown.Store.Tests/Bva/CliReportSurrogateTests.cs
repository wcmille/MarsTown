using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Bva;

/// <summary>contracts/marstown-cli.md: one JSON document out, exit 0 stored, 1 rejected, 2 tool error.</summary>
public sealed class CliReportSurrogateTests
{
    // Boundary: a message cut at its 2000-character limit in the middle of an emoji. JSON.stringify writes the
    // lone high surrogate as the escape \ud83d; the text is valid JSON syntax (the SQLite trigger accepts it).
    [Fact]
    public void A_message_ending_in_a_lone_surrogate_escape_gets_a_json_answer_instead_of_an_exception()
    {
        using var s = new ScenarioScript("W1");
        var report = "{\"template_version\":1,\"actor\":\"agent\",\"agent\":\"Hodor\",\"kind\":\"progress\",\"message\":\""
            + new string('m', 1999) + "\\ud83d\"}";

        var outcome = Command.Run(s, "W1", "report", "--json", report);

        Assert.Contains(outcome.Exit, new[] { 0, 1 });
        Assert.Contains((string?)outcome.Json["status"], new[] { "stored", "rejected" });
    }
}
