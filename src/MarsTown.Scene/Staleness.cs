namespace MarsTown.Scene;

/// <summary>Stale and unreadable marks come from 003's own signals (contracts/colony-input.md), never invented here.</summary>
public static class Staleness
{
    private static readonly HashSet<string> FeatureCodes = new(StringComparer.Ordinal) { "spec-file-missing", "status-out-of-step" };
    private static readonly HashSet<string> StoreCodes = new(StringComparer.Ordinal) { "store-missing", "store-unreadable" };

    /// <summary>A feature is stale when its status is out of step or a staleness warning names it.</summary>
    public static bool IsFeatureStale(ColonyView view, FeatureView feature)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(feature);
        return IsFeatureStale(StaleFeatureIds(view), feature);
    }

    /// <summary>As <see cref="IsFeatureStale(ColonyView, FeatureView)"/>, with the ids named by staleness warnings read once.</summary>
    internal static bool IsFeatureStale(IReadOnlySet<string> staleIds, FeatureView feature) =>
        feature.StatusSynced == false || (feature.Id is not null && staleIds.Contains(feature.Id));

    /// <summary>The feature ids a staleness warning names, read in one pass over the warnings.</summary>
    internal static IReadOnlySet<string> StaleFeatureIds(ColonyView view) =>
        view.Warnings.Where(w => w.Code is string code && FeatureCodes.Contains(code) && w.Subject is not null).Select(w => w.Subject!).ToHashSet(StringComparer.Ordinal);

    /// <summary>The agents section is stale when the store is missing or unreadable.</summary>
    public static bool AgentsStale(ColonyView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Warnings.Any(w => w.Code is string code && StoreCodes.Contains(code));
    }

    /// <summary>
    /// The houses of agents whose definition file has no name. 003 still adds such an agent, named from the file
    /// name (broken.md is Broken), with the house "house:broken"; that house is drawn as unreadable.
    /// </summary>
    public static IReadOnlySet<string> UnreadableHouses(ColonyView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Warnings
            .Where(w => w.Code == "agent-name-missing" && !string.IsNullOrEmpty(w.Subject))
            .Select(w => "house:" + Path.GetFileNameWithoutExtension(w.Subject!).ToLowerInvariant())
            .ToHashSet(StringComparer.Ordinal);
    }
}
