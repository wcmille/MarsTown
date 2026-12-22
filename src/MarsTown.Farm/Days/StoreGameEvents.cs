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

        Write("progress", gameEvent.Message, detail);
    }

    /// <summary>Writes a template v2 report by the commander as the game's agent at the farm; throws when the store rejects it.</summary>
    private void Write(string kind, string message, JsonObject detail)
    {
        var report = GameReport.Envelope(kind, PlaceType, message, detail);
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
        Write(
            "test_result",
            testResult.Readable
                ? $"Sol {testResult.Sol} test run: {red} red, {testResult.Results.Count - red} green recorded."
                : $"Sol {testResult.Sol} test run could not be read.",
            new JsonObject
            {
                ["source"] = "game",
                ["outcome"] = testResult.Readable ? "ok" : "unreadable",
                ["sol"] = testResult.Sol,
                ["results"] = results,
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

    /// <summary>
    /// Reads the game's farm progress newest first, a page at a time, doubling the page until a new day is found or
    /// the history runs out (perf D5): the usual case, a new day as the latest farm event, reads one row.
    /// </summary>
    public GameEvent? LatestNewDay()
    {
        for (var limit = 1; ; limit = (int)Math.Min(2L * limit, int.MaxValue))
        {
            var rows = Store.History(new HistoryFilter { Agent = FarmSettings.GameAgent, Kind = "progress", PlaceType = PlaceType, Limit = limit }).Rows;
            if (rows.LastOrDefault(r => r["detail"]?["event"]?.GetValue<string>() is GameEvent.NewDayOk or GameEvent.NewDayFailed) is { } row)
            {
                return new GameEvent(
                    row["detail"]!["event"]!.GetValue<string>(),
                    row["detail"]!["sol"]?.GetValue<int>(),
                    row["detail"]!["reason"]?.GetValue<string>(),
                    row["message"]!.GetValue<string>());
            }

            if (rows.Count < limit)
            {
                return null;
            }
        }
    }
}
