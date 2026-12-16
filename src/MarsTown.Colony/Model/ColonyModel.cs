namespace MarsTown.Colony.Model;

/// <summary>
/// The derived colony (data-model.md <c>Colony</c>). Named <c>ColonyModel</c> because <c>Colony</c> is the namespace.
/// </summary>
public sealed record ColonyModel(
    IReadOnlyList<Feature> Features,
    IReadOnlyList<AgentInfo> Agents,
    IReadOnlyList<Place> Places,
    IReadOnlyList<MapObject> Objects,
    IReadOnlyList<TrashItem> Trash,
    IReadOnlyList<WatneyMessage> Messages,
    IReadOnlyList<ReviewFlag> ReviewFlags,
    IReadOnlyList<Warning> Warnings)
{
    public const int ModelVersion = 1;

    /// <summary>What contributors added (research R17); empty when none.</summary>
    public Contributors.ColonyExtensions Extensions { get; init; } = Contributors.ColonyExtensions.Empty;

    /// <summary>
    /// The same colony with every list in its fixed order (research R12): features by number then id, unnumbered
    /// after; agents by name; places by type then id; objects by kind then id; trash by kind then name; messages
    /// oldest first; review flags by feature; warnings by code, subject, message. All comparisons are ordinal.
    /// </summary>
    public ColonyModel Ordered() => this with
    {
        Features = [.. Features.OrderBy(f => f.Number is null).ThenBy(f => f.Number).ThenBy(f => f.Id, StringComparer.Ordinal)],
        Agents = [.. Agents.OrderBy(a => a.Name, StringComparer.Ordinal)],
        Places = [.. Places.OrderBy(p => p.Type, StringComparer.Ordinal).ThenBy(p => p.Id, StringComparer.Ordinal)],
        Objects = [.. Objects.OrderBy(o => o.Kind, StringComparer.Ordinal).ThenBy(o => o.Id, StringComparer.Ordinal)],
        Trash = [.. Trash.OrderBy(t => t.Kind, StringComparer.Ordinal).ThenBy(t => t.Name, StringComparer.Ordinal)],
        Messages = [.. Messages.OrderBy(m => m.RecordedAt, StringComparer.Ordinal)],
        ReviewFlags = [.. ReviewFlags.OrderBy(r => r.Feature, StringComparer.Ordinal).ThenBy(r => r.To, StringComparer.Ordinal)],
        Warnings = [.. Warnings.OrderBy(w => w.Code, StringComparer.Ordinal).ThenBy(w => w.Subject, StringComparer.Ordinal).ThenBy(w => w.Message, StringComparer.Ordinal)],
    };
}
