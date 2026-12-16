namespace MarsTown.Aliens;

/// <summary>
/// One Floyd's attack site: a worktree path (compared ignoring case), the branch of its latest event as a label, its
/// Floyd's hunt state, its aliens in first-event order, and its rank among the listed sites (data-model.md AlienSite).
/// </summary>
public sealed record AlienSite(string WorktreePath, string Branch, FloydState Floyd, IReadOnlyList<Alien> Aliens, int Index)
{
    /// <summary>Dead aliens of this path whose fix is on main (US6): not in <see cref="Aliens"/>, still counted.</summary>
    public int LandedBodies { get; init; }

    /// <summary>Open and wounded aliens of this site: the number its label shows.</summary>
    public int OpenWoundedCount => Aliens.Count(a => a.IsActive);
}

/// <summary>
/// Groups the aliens and the Floyds by worktree path into the listed sites (FR-017 to FR-019): a path is listed while
/// it has an open or wounded alien or its Floyd is out, and with only dead or closed aliens until a game test run newer
/// than its last alien event (D11); the run that killed them is not newer, so the site stays until the next day.
/// Sites are ordered by path, ordinal (FR-018). Dead aliens whose fix commit is in <c>landed</c> are left out of the
/// grouping (US6), so they take no slot and a path left with nothing to show is not listed.
/// </summary>
internal static class AlienSites
{
    public static IReadOnlyList<AlienSite> List(
        IReadOnlyList<Alien> all, IReadOnlyList<(FloydState State, long LastId, WorktreeKey Key)> floyds, long lastGameRun, IReadOnlySet<string>? landed = null)
    {
        var hidden = all.Where(a => Landed(a, landed)).ToList();
        var aliens = all.Except(hidden).ToList();
        var paths = aliens.Select(a => a.Worktree.WorktreePath).Concat(floyds.Select(f => f.Key.WorktreePath)).Distinct(StringComparer.OrdinalIgnoreCase);
        return [.. paths
            .Select(path => Site(path, aliens, floyds, lastGameRun))
            .OfType<AlienSite>()
            .OrderBy(s => s.WorktreePath, StringComparer.Ordinal)
            .Select((s, i) => s with { Index = i, LandedBodies = hidden.Count(a => Same(a.Worktree.WorktreePath, s.WorktreePath)) })];
    }

    private static AlienSite? Site(string path, IReadOnlyList<Alien> aliens, IReadOnlyList<(FloydState State, long LastId, WorktreeKey Key)> floyds, long lastGameRun)
    {
        var own = aliens.Where(a => Same(a.Worktree.WorktreePath, path)).ToList();
        var floyd = floyds.Where(f => Same(f.Key.WorktreePath, path)).Select(f => ((FloydState State, long LastId, WorktreeKey Key)?)f).SingleOrDefault();
        var lastAlienEvent = own.Count == 0 ? 0 : own.Max(a => a.History[^1].EventId);
        var listed = own.Any(a => a.IsActive) || floyd?.State is FloydState.Hunting or FloydState.AtSite || (own.Count > 0 && lastGameRun <= lastAlienEvent);
        if (!listed)
        {
            return null;
        }

        var label = own.Select(a => (Id: a.History[^1].EventId, Key: a.Worktree))
            .Concat(floyd is { } f ? [(Id: f.LastId, f.Key)] : [])
            .MaxBy(l => l.Id).Key;
        return new AlienSite(label.WorktreePath, label.Branch, floyd?.State ?? FloydState.Home, own, 0);
    }

    private static bool Landed(Alien alien, IReadOnlySet<string>? landed) =>
        alien.State == AlienState.Dead && alien.FixCommit is string commit && landed is not null && landed.Contains(commit);

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
