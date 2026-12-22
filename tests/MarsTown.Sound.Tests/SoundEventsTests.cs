using System.Text.Json.Nodes;
using static MarsTown.Sound.Tests.History;

namespace MarsTown.Sound.Tests;

/// <summary>015 plan.md "Event kinds": history rows to sound events, by id and kind only.</summary>
public sealed class SoundEventsTests
{
    [Fact]
    public void Maps_each_kind_that_sounds()
    {
        var json = Json(
            Row(1, "started"),
            Row(2, "bug_found"),
            Row(3, "decision_request", detail: new JsonObject { ["subject_kind"] = "merge", ["subject"] = "b" }),
            Row(4, "progress", detail: new JsonObject { ["event"] = "new_day_ok", ["sol"] = 4 }, agent: "MarsTown"),
            Row(5, "spec_status", detail: new JsonObject { ["status"] = "Planned" }, agent: "commander"),
            Row(6, "decision", detail: new JsonObject { ["refused"] = true, ["action"] = "merge" }, agent: "Watney"));

        Assert.Equal(
            [new SoundEvent(1, SoundKind.AgentStarts), new SoundEvent(2, SoundKind.AlienFound), new SoundEvent(3, SoundKind.DecisionRequest),
             new SoundEvent(4, SoundKind.SolRollover), new SoundEvent(5, SoundKind.MarkPlanned), new SoundEvent(6, SoundKind.WatneyDeclines)],
            SoundEvents.Read(json));
    }

    [Fact]
    public void A_test_run_gives_red_and_green_once_each()
    {
        Assert.Equal([new SoundEvent(7, SoundKind.TestRed)], SoundEvents.Read(Json(TestResult(7, "red", "red"))));
        Assert.Equal([new SoundEvent(8, SoundKind.TestGreen)], SoundEvents.Read(Json(TestResult(8, "green"))));
        Assert.Equal([new SoundEvent(9, SoundKind.TestRed), new SoundEvent(9, SoundKind.TestGreen)], SoundEvents.Read(Json(TestResult(9, "green", "red"))));
    }

    [Fact]
    public void Other_rows_are_silent()
    {
        var json = Json(
            Row(1, "progress", detail: new JsonObject { ["tasks_done"] = 3 }),
            Row(2, "progress", detail: new JsonObject { ["event"] = "new_day_failed" }, agent: "MarsTown"),
            Row(3, "done"),
            Row(4, "narration", "started bug_found decision_request"),
            Row(5, "spec_status", detail: new JsonObject { ["status"] = "Draft" }),
            Row(6, "decision", detail: new JsonObject { ["refused"] = false }),
            Row(7, "test_result", detail: new JsonObject { ["outcome"] = "unreadable", ["results"] = new JsonArray() }));

        Assert.Empty(SoundEvents.Read(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"rows\": 3}")]
    [InlineData("[{\"kind\": 5}]")]
    public void Bad_input_gives_no_events(string? json)
    {
        Assert.Empty(SoundEvents.Read(json));
    }

    [Fact]
    public void Reads_the_rows_object_and_the_id_field()
    {
        var json = new JsonObject { ["rows"] = new JsonArray(new JsonObject { ["id"] = 12, ["kind"] = "started" }) }.ToJsonString();
        Assert.Equal([new SoundEvent(12, SoundKind.AgentStarts)], SoundEvents.Read(json));
    }

    [Fact]
    public void Agent_text_never_changes_the_kind()
    {
        // The message and the agent name are written by agents: a row sounds only by its kind (015 edge cases).
        var json = Json(Row(1, "started", "bug_found test_result red decision_request", agent: "bug_found"));
        Assert.Equal([new SoundEvent(1, SoundKind.AgentStarts)], SoundEvents.Read(json));
    }

    [Fact]
    public void The_ticker_events_give_the_same_sounds_as_the_rows()
    {
        // The history is parsed once, by the ticker; the sound events come from its events (performance).
        var json = Json(
            Row(1, "started"),
            Row(2, "bug_found"),
            Row(3, "decision_request"),
            Row(4, "progress", detail: new JsonObject { ["event"] = "new_day_ok" }),
            Row(5, "progress", detail: new JsonObject { ["event"] = "new_day_failed" }),
            Row(6, "spec_status", detail: new JsonObject { ["status"] = "Planned" }),
            Row(7, "spec_status", detail: new JsonObject { ["status"] = "Draft" }),
            Row(8, "decision", detail: new JsonObject { ["refused"] = true }),
            Row(9, "decision", detail: new JsonObject { ["refused"] = false }),
            TestResult(10, "green", "red"),
            TestResult(11, "red", "red"),
            Row(12, "test_result"),
            Row(13, "narration", "started"));

        Assert.Equal(9, SoundEvents.Read(json).Count);
        Assert.Equal(SoundEvents.Read(json), SoundEvents.From(Scene.Ticker.Read(json)));
    }

    [Fact]
    public void A_sound_event_carries_no_text()
    {
        Assert.DoesNotContain(typeof(SoundEvent).GetProperties(), p => p.PropertyType == typeof(string));
    }
}
