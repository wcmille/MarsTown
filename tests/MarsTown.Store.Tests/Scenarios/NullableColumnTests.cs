using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>
/// Every query gives an optional text column as JSON null when the report left it out and as the stored string when
/// it gave one: the history's feature, place type and message, the in-worktree feature, the spec status's
/// changed_by and changed_at, and the subject state's agent.
/// </summary>
public sealed class NullableColumnTests
{
    [Fact]
    public void The_history_gives_null_for_a_missing_feature_place_type_and_message()
    {
        using var s = new TempStore();
        s.Report(Reports.Make(agent: "Hodor"));
        s.Report(Reports.Make(agent: "Hodor", kind: "progress", feature: "002-colony-store", placeType: "construction-site", message: "m"));

        var rows = s.Store().History(new HistoryFilter()).Rows;

        Assert.Equal(
            new[] { "(null):(null):(null)", "002-colony-store:construction-site:m" },
            rows.Select(r => $"{Shown(r["feature"])}:{Shown(r["place_type"])}:{Shown(r["message"])}"));
    }

    [Fact]
    public void In_worktree_gives_null_for_a_missing_feature()
    {
        using var s = new TempStore();
        s.Report(Reports.Make(agent: "Hodor"));
        s.Report(Reports.Make(agent: "Ada", feature: "002-colony-store"));

        var rows = s.Store().InWorktree(null).Rows;

        Assert.Equal(new[] { "Ada:002-colony-store", "Hodor:(null)" }, rows.Select(r => $"{r["agent"]}:{Shown(r["feature"])}"));
    }

    [Fact]
    public void Spec_status_gives_null_for_a_missing_changed_by_and_changed_at()
    {
        using var s = new TempStore();
        s.Report(Reports.Make(agent: "Scrooge", kind: "spec_status", feature: "001-a", detailJson: """{"status":"Draft"}"""));
        s.Report(Reports.Make(agent: "Scrooge", kind: "spec_status", feature: "002-b", detailJson: """{"status":"Planned","changed_by":"dev","changed_at":"2026-12-16T01:15:00Z"}"""));

        var rows = s.Store().SpecStatus(null).Rows;

        Assert.Equal(
            new[] { "001-a:(null):(null)", "002-b:dev:2026-12-16T01:15:00Z" },
            rows.Select(r => $"{r["feature"]}:{Shown(r["changed_by"])}:{Shown(r["changed_at"])}"));
    }

    [Fact]
    public void Subject_state_gives_null_for_a_subject_without_an_agent()
    {
        using var s = new TempStore();
        s.Report(State("house", "Ada", "build-house"));
        s.Report(State("facility", null, "build-facility"));

        var rows = s.Store().SubjectState().Rows;

        Assert.Equal(new[] { "house:Ada", "facility:(null)" }, rows.Select(r => $"{r["subject"]}:{Shown(r["subject_agent"])}"));
    }

    private static string Shown(JsonNode? node) => node is null ? "(null)" : node.GetValue<string>();

    private static string State(string subject, string? agent, string action)
    {
        var detail = new JsonObject { ["state"] = "built", ["subject"] = subject, ["action"] = action, ["result"] = "done" };
        if (agent is not null)
        {
            detail["agent"] = agent;
        }

        return V2Cases.Make("decision", detail.ToJsonString(), agent: "Commander", actor: "commander");
    }
}
