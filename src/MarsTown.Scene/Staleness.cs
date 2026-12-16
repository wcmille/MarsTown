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
        return feature.StatusSynced == false
            || view.Warnings.Any(w => w.Code is string code && FeatureCodes.Contains(code) && w.Subject is not null && w.Subject == feature.Id);
    }

    /// <summary>The agents section is stale when the store is missing or unreadable.</summary>
    public static bool AgentsStale(ColonyView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Warnings.Any(w => w.Code is string code && StoreCodes.Contains(code));
    }

    /// <summary>The agent definition files the model could not read a name from, in warning order.</summary>
    public static IReadOnlyList<string> UnreadableAgentFiles(ColonyView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return [.. view.Warnings.Where(w => w.Code == "agent-name-missing").Select(w => w.Subject ?? "?")];
    }
}
