using System.Text.Json.Nodes;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests;

/// <summary>T004: the desk's view of the 002 template v2 store (contract 4.4, 4.5, section 7).</summary>
public sealed class StoreSmokeTests
{
    [Fact]
    public void A_desk_question_is_open_until_answered_and_a_typed_request_never_is()
    {
        using var fixture = new DeskFixture();
        var question = fixture.Question("Hodor", "which of A or B?");
        fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "agent",
            ["agent"] = "Belle",
            ["kind"] = "question",
            ["message"] = "may I download it?",
            ["detail"] = new JsonObject { ["request"] = "download" },
        });

        var open = fixture.Store.OpenQuestions().Rows;
        Assert.Equal(question, Assert.Single(open)["event_id"]!.GetValue<long>());

        fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = "Commander",
            ["kind"] = "answer",
            ["message"] = "A",
            ["detail"] = new JsonObject { ["question_id"] = question },
        });

        Assert.Empty(fixture.Store.OpenQuestions().Rows);
    }
}
