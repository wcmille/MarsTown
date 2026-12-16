using System.Text.Json.Nodes;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>
/// T055 (developer decision 2026-12-16): an agent's live <c>progress</c> report may show more floors than the merged
/// <c>tasks.md</c>, as <c>tasks_tentative_done</c>; the markdown stays definitive.
/// </summary>
public sealed class TentativeProgressTests
{
    private const string Tasks = "- [x] T001 a\n- [ ] T002 b\n- [ ] T003 c\n- [ ] T004 d\n";

    private static JsonNode? Report(JsonNode? tasksDone, string kind = "progress", string feature = "001-a") => new JsonObject
    {
        ["step"] = "report",
        ["report"] = new JsonObject
        {
            ["actor"] = "agent",
            ["agent"] = "Hodor",
            ["kind"] = kind,
            ["feature"] = feature,
            ["detail"] = new JsonObject { ["tasks_done"] = tasksDone },
        },
    };

    /// <summary>The <c>tasks_tentative_done</c> of feature 001-a after the steps; the JSON must have the key.</summary>
    private static JsonNode? Tentative(string tasks, bool real, params JsonNode?[] steps)
    {
        var files = new JsonObject
        {
            ["specs/001-a/spec.md"] = "# Feature Specification: A\n\n**Status**: Draft\n",
            ["specs/001-a/tasks.md"] = tasks,
        };

        var scenario = new JsonObject
        {
            ["fixture"] = new JsonObject { ["files"] = files, ["store"] = real ? "real" : "missing" },
            ["script"] = new JsonArray([.. steps]),
            ["expected"] = new JsonObject(),
        };
        JsonObject? feature = null;
        var result = ScenarioRunner.Check("tentative progress", scenario, context =>
        {
            feature = JsonNode.Parse(ScenarioRunner.DeriveColony(context))!["features"]![0]!.AsObject();
            return "{}";
        });
        Assert.True(result.Passed, result.Message);
        Assert.True(feature!.ContainsKey("tasks_tentative_done"), "tasks_tentative_done is always written");
        Assert.Equal(1, feature["tasks_done"]!.GetValue<int>()); // the markdown count stays definitive
        return feature["tasks_tentative_done"];
    }

    private static int? Value(JsonNode? node) => node?.GetValue<int>();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_live_progress_report_ahead_of_the_markdown_gives_its_count(bool real) =>
        Assert.Equal(3, Value(Tentative(Tasks, real, Report(3))));

    [Fact]
    public void The_count_is_capped_at_the_features_total() =>
        Assert.Equal(4, Value(Tentative(Tasks, false, Report(9))));

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void A_count_not_ahead_of_the_markdown_gives_null(int count) =>
        Assert.Null(Tentative(Tasks, false, Report(count)));

    [Fact]
    public void An_expired_report_gives_null() =>
        Assert.Null(Tentative(Tasks, false, Report(3), JsonNode.Parse("""{"step":"advance-clock","minutes":30}""")));

    [Fact]
    public void A_later_done_report_ends_it() =>
        Assert.Null(Tentative(Tasks, false, Report(3), Report(null, "done")));

    [Fact]
    public void No_store_gives_null() => Assert.Null(Tentative(Tasks, false));

    [Theory]
    [InlineData("\"3\"")]
    [InlineData("-1")]
    [InlineData("2.5")]
    [InlineData("null")]
    public void A_value_that_is_not_a_whole_number_of_0_or_more_is_ignored(string value)
    {
        Assert.Null(Tentative(Tasks, false, Report(JsonNode.Parse(value))));
    }

    [Fact]
    public void An_ignored_value_gives_no_warning()
    {
        var scenario = new JsonObject
        {
            ["fixture"] = new JsonObject { ["files"] = new JsonObject { ["specs/001-a/spec.md"] = "# Feature Specification: A\n\n**Status**: Draft\n", ["specs/001-a/tasks.md"] = Tasks } },
            ["script"] = new JsonArray(Report(-1)),
            ["expected"] = JsonNode.Parse("""{"warnings":[{"code":"agent-unknown","subject":"Hodor","message":"reports from an agent with no definition file; no house and no place"},{"code":"status-out-of-step","subject":"001-a","message":"the store has no copy; the spec file says Draft"}]}"""),
        };

        var result = ScenarioRunner.Check("tentative warnings", scenario, ScenarioRunner.DeriveParts("warnings"));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void A_report_for_another_feature_does_not_count() =>
        Assert.Null(Tentative(Tasks, false, Report(3, feature: "002-b")));

    [Fact]
    public void A_feature_with_no_task_lines_gives_null()
    {
        var scenario = new JsonObject
        {
            ["fixture"] = new JsonObject { ["files"] = new JsonObject { ["specs/001-a/spec.md"] = "# Feature Specification: A\n\n**Status**: Draft\n" } },
            ["script"] = new JsonArray(Report(3)),
            ["expected"] = JsonNode.Parse("""{"features":[{"id":"001-a","number":1,"name":"A","status":"Draft","status_text":"Draft","status_synced":false,"stage":"blueprint","tasks_done":0,"tasks_remaining":0,"placeholder_height":true,"progress":0,"tasks_tentative_done":null}]}"""),
        };

        var result = ScenarioRunner.Check("tentative no tasks", scenario, ScenarioRunner.DeriveParts("features"));

        Assert.True(result.Passed, result.Message);
    }
}
