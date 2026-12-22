using MarsTown.Scene;

namespace MarsTown.Sound;

/// <summary>
/// The colony state some sounds follow (plan.md): each feature's done count and whether it is Done, and the aliens that
/// are dead and not dead. Read only from the colony view.
/// </summary>
public sealed record SoundFacts(IReadOnlyDictionary<string, int> TasksDone, IReadOnlySet<string> DoneFeatures, IReadOnlySet<string> DeadAliens, IReadOnlySet<string> LiveAliens)
{
    private const string Done = "Done";
    private const string Dead = "dead";

    /// <summary>The facts of <paramref name="view"/>; null when there is no colony to read (a refusal or an empty colony).</summary>
    public static SoundFacts? From(ColonyView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.Refusal is not null || view.IsEmptyColony)
        {
            return null;
        }

        var features = view.Features.Where(f => f.Id is not null).GroupBy(f => f.Id!, StringComparer.Ordinal).Select(g => g.First()).ToList();
        var aliens = view.Alien?.Sites.SelectMany(s => s.Shapes).ToList() ?? [];
        return new SoundFacts(
            features.ToDictionary(f => f.Id!, f => Math.Max(f.TasksDone, f.TasksTentativeDone ?? 0), StringComparer.Ordinal),
            features.Where(f => string.Equals(f.Status, Done, StringComparison.OrdinalIgnoreCase)).Select(f => f.Id!).ToHashSet(StringComparer.Ordinal),
            aliens.Where(a => a.State == Dead).Select(a => a.Id).ToHashSet(StringComparer.Ordinal),
            aliens.Where(a => a.State != Dead).Select(a => a.Id).ToHashSet(StringComparer.Ordinal));
    }

    /// <summary>The kinds whose state changed from <paramref name="before"/> to <paramref name="after"/>, in table order; none when either is missing.</summary>
    public static IReadOnlyList<SoundKind> Changes(SoundFacts? before, SoundFacts? after)
    {
        if (before is null || after is null)
        {
            return [];
        }

        var kinds = new List<SoundKind>();
        if (after.TasksDone.Any(f => before.TasksDone.TryGetValue(f.Key, out var was) && f.Value > was))
        {
            kinds.Add(SoundKind.TaskComplete);
        }

        if (after.DoneFeatures.Any(f => before.TasksDone.ContainsKey(f) && !before.DoneFeatures.Contains(f)))
        {
            kinds.Add(SoundKind.FeatureDone);
        }

        if (after.DeadAliens.Any(before.LiveAliens.Contains))
        {
            kinds.Add(SoundKind.AlienDies);
        }

        if (!after.TasksDone.Keys.ToHashSet().SetEquals(before.TasksDone.Keys))
        {
            kinds.Add(SoundKind.HouseChanges);
        }

        return kinds;
    }
}
