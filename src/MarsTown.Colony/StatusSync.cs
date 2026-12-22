using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Colony;

/// <summary>One spec the sync wrote: its new status and whether the change was flagged for review.</summary>
public sealed record SyncedSpec(string Feature, string To, bool Flagged);

/// <summary>What one sync did.</summary>
public sealed record SyncResult(IReadOnlyList<SyncedSpec> Synced, int Unchanged)
{
    /// <summary>The <c>sync-status</c> answer (contracts/marstown-cli.md).</summary>
    public JsonObject ToJson() => new()
    {
        ["status"] = "ok",
        ["synced"] = new JsonArray([.. Synced.Select(s => (JsonNode)new JsonObject { ["feature"] = s.Feature, ["to"] = s.To, ["flagged"] = s.Flagged })]),
        ["unchanged"] = Unchanged,
    };

    public bool Equals(SyncResult? other) =>
        other is not null && Unchanged == other.Unchanged && Synced.SequenceEqual(other.Synced);

    public override int GetHashCode() => HashCode.Combine(Unchanged, Synced.Count);
}

/// <summary>
/// The status sync (FR-014, research R10): each spec file's status line is the authority; the store's copy is
/// brought in step. A first copy is a baseline; a change from an existing copy is flagged for the developer's
/// review (<c>detail.from</c>) with who made it, from the repository history. Written as actor <c>watney</c>,
/// agent <c>StatusSync</c> (R8).
/// </summary>
public sealed class StatusSync(string folder, IStoreReader reader, IStoreWriter writer, IClock clock)
{
    public const string AgentName = "StatusSync";

    public SyncResult Run()
    {
        var copies = reader.State == StoreState.Available
            ? reader.SpecStatuses().ToDictionary(c => c.Feature, StringComparer.Ordinal)
            : [];
        var synced = new List<SyncedSpec>();
        var unchanged = 0;
        foreach (var spec in SpecReader.ReadAll(folder))
        {
            var status = SpecReader.ParseStatus(spec.SpecText).Status;
            var copy = copies.GetValueOrDefault(spec.Id);
            if (copy?.Status == status)
            {
                unchanged++;
                continue;
            }

            Write(spec.Id, status, copy?.Status);
            synced.Add(new SyncedSpec(spec.Id, status, copy is not null));
        }

        return new SyncResult(synced, unchanged);
    }

    private void Write(string feature, string status, string? from)
    {
        var detail = new JsonObject { ["status"] = status };
        if (from is not null)
        {
            detail["from"] = from;
        }

        detail["changed_by"] = GitReader.StatusLineAuthor(folder, SpecLayout.RelativeSpecFile(feature));
        detail["changed_at"] = ColonyStore.FormatTime(clock.UtcNow);
        var report = new JsonObject
        {
            ["template_version"] = 1,
            ["actor"] = "watney",
            ["agent"] = AgentName,
            ["kind"] = "spec_status",
            ["feature"] = feature,
            ["detail"] = detail,
        };
        if (writer.Report(report) is { } rejected)
        {
            throw new InvalidOperationException($"the store rejected the status sync of {feature}: {rejected}");
        }
    }
}
