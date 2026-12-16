using System.Text.Json.Nodes;

namespace MarsTown.Store;

/// <summary>One thing wrong with a report: the field (or "$" for the whole report) and a message naming the problem.</summary>
public sealed record Reason(string Field, string Message);

/// <summary>The outcome of <see cref="ColonyStore.Report"/>.</summary>
public abstract record ReportResult
{
    public abstract JsonObject ToJson();
}

public sealed record ReportStored(long EventId, string RecordedAt) : ReportResult
{
    public override JsonObject ToJson() => new()
    {
        ["status"] = "stored",
        ["event_id"] = EventId,
        ["recorded_at"] = RecordedAt,
    };
}

public sealed record ReportRejected(IReadOnlyList<Reason> Reasons) : ReportResult
{
    public override JsonObject ToJson()
    {
        var reasons = new JsonArray();
        foreach (var reason in Reasons)
        {
            reasons.Add(new JsonObject { ["field"] = reason.Field, ["message"] = reason.Message });
        }

        return new JsonObject { ["status"] = "rejected", ["reasons"] = reasons };
    }
}
