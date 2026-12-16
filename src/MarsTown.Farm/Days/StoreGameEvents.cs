using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Farm.Days;

/// <summary>
/// Start new day events in the colony store (research R5, contracts/ports.md): kind <c>progress</c> by actor
/// <c>commander</c>, agent <c>MarsTown</c>, place type <c>farm</c>, with <c>detail.event</c>, <c>sol</c> and <c>reason</c>.
/// </summary>
public sealed class StoreGameEvents(ColonyStore store, IGitHead? head = null) : IGameEvents
{
    public const string PlaceType = "farm";

    public ColonyStore Store { get; } = store;

    /// <summary>The folder's HEAD for the green results' fix commit (009 US6); null writes none.</summary>
    public IGitHead? Head { get; } = head;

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
        var commit = FixCommit();
        var results = new JsonArray([.. testResult.Results.Select(r =>
        {
            var result = new JsonObject { ["test"] = r.Name, ["result"] = r.Outcome == TestColor.Red ? "red" : "green" };
            if (r.Outcome == TestColor.Green && commit is not null)
            {
                result["commit"] = commit;
            }

            return (JsonNode)result;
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
                ? $"Sol {testResult.Sol} test run: {red} red, {testResult.Results.Count - red} green recorded."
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

    /// <summary>The folder's HEAD when its tree is clean and it is a commit the store accepts (7 to 64 hex), else null (009 US6, D14).</summary>
    private string? FixCommit()
    {
        try
        {
            return Head?.Read() is { Clean: true, Commit: var c } && c.Length is >= 7 and <= 64 && c.All(char.IsAsciiHexDigit) ? c : null;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return null;
        }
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
