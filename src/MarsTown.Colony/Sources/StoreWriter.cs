using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Colony.Sources;

/// <summary>Writes reports through the 002 store's report path, as the store's own <c>report</c> command does.</summary>
public sealed class StoreWriter(ColonyStore store) : IStoreWriter
{
    public string? Report(JsonObject report) => store.Report(report.ToJsonString()) switch
    {
        ReportStored => null,
        ReportRejected rejected => string.Join("; ", rejected.Reasons.Select(r => $"{r.Field}: {r.Message}")),
        var other => other.ToJson().ToJsonString(),
    };
}
