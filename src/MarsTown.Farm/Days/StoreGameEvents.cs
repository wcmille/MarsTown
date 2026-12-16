using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Farm.Days;

/// <summary>
/// Start new day events in the colony store (research R5, contracts/ports.md): kind <c>progress</c> by actor
/// <c>commander</c>, agent <c>MarsTown</c>, place type <c>farm</c>, with <c>detail.event</c>, <c>sol</c> and <c>reason</c>.
/// </summary>
public sealed class StoreGameEvents(ColonyStore store) : IGameEvents
{
    public const string PlaceType = "farm";

    public ColonyStore Store { get; } = store;

    public void Record(GameEvent gameEvent)
    {
        var detail = new JsonObject { ["event"] = gameEvent.Event };
        if (gameEvent.Sol is { } sol)
        {
            detail["sol"] = sol;
        }

        if (gameEvent.Reason is { } reason)
        {
            detail["reason"] = reason;
        }

        var report = new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = FarmSettings.GameAgent,
            ["kind"] = "progress",
            ["place_type"] = PlaceType,
            ["message"] = gameEvent.Message,
            ["detail"] = detail,
        };
        Write(report);
    }

    private void Write(JsonObject report)
    {
        if (Store.Report(report.ToJsonString()) is ReportRejected rejected)
        {
            throw new InvalidOperationException("the store rejected a game event: " + string.Join("; ", rejected.Reasons.Select(r => r.Message)));
        }
    }

    /// <summary>Kind <c>test_result</c> (template v2 section 4.2): source <c>game</c>, outcome <c>ok</c> or <c>unreadable</c>, the sol and the results.</summary>
    public void RecordTestResult(TestResultEvent testResult)
    {
        var results = new JsonArray([.. testResult.Results.Select(r => (JsonNode)new JsonObject
        {
            ["test"] = r.Name,
            ["result"] = r.Outcome == TestColor.Red ? "red" : "green",
        })]);
        var red = testResult.Results.Count(r => r.Outcome == TestColor.Red);
        Write(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = FarmSettings.GameAgent,
            ["kind"] = "test_result",
            ["place_type"] = PlaceType,
            ["message"] = testResult.Readable
                ? $"Sol {testResult.Sol} test run: {red} red, {testResult.Results.Count - red} green among tracked tests."
                : $"Sol {testResult.Sol} test run could not be read.",
            ["detail"] = new JsonObject
            {
                ["source"] = "game",
                ["outcome"] = testResult.Readable ? "ok" : "unreadable",
                ["sol"] = testResult.Sol,
                ["results"] = results,
            },
        });
    }

    public GameEvent? LatestNewDay()
    {
        var rows = Store.History(new HistoryFilter { Agent = FarmSettings.GameAgent, Kind = "progress", PlaceType = PlaceType }).Rows;
        return rows
            .Where(r => r["detail"]?["event"]?.GetValue<string>() is GameEvent.NewDayOk or GameEvent.NewDayFailed)
            .Select(r => new GameEvent(
                r["detail"]!["event"]!.GetValue<string>(),
                r["detail"]!["sol"]?.GetValue<int>(),
                r["detail"]!["reason"]?.GetValue<string>(),
                r["message"]!.GetValue<string>()))
            .LastOrDefault();
    }
}
