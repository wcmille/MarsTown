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
        if (Store.Report(report.ToJsonString()) is ReportRejected rejected)
        {
            throw new InvalidOperationException("the store rejected a game event: " + string.Join("; ", rejected.Reasons.Select(r => r.Message)));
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
