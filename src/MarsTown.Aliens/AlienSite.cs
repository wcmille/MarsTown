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
/// it has an open or wounded alien or its Floyd is out. A site that had aliens and has none open or wounded now is
/// retired at once (developer, 2026-12-22, replacing the next-game-run rule of D11); its bodies stay in the colony.
/// Sites are ordered by path, ordinal (FR-018). Dead aliens whose fix commit is in <c>landed</c> are left out of the
/// grouping (US6), so they take no slot and a path left with nothing to show is not listed.
/// </summary>
internal static class AlienSites
{
    public static IReadOnlyList<AlienSite> List(
        IReadOnlyList<Alien> all, IReadOnlyList<(FloydState State, long LastId, WorktreeKey Key)> floyds, IReadOnlySet<string>? landed = null, FoldCost? cost = null)
    {
        cost?.Visit(all.Count + floyds.Count);
        var hidden = all.Where(a => Landed(a, landed)).ToList();
        var aliens = all.Except(hidden).ToList();
        var paths = aliens.Select(a => a.Worktree.WorktreePath).Concat(floyds.Select(f => f.Key.WorktreePath)).Distinct(StringComparer.OrdinalIgnoreCase);

        // Grouped once by path, so each site reads only its own (D7).
        var ownBy = aliens.ToLookup(a => a.Worktree.WorktreePath, StringComparer.OrdinalIgnoreCase);
        var floydBy = floyds.ToLookup(f => f.Key.WorktreePath, StringComparer.OrdinalIgnoreCase);
        var hiddenBy = hidden.CountBy(a => a.Worktree.WorktreePath, StringComparer.OrdinalIgnoreCase).ToDictionary(StringComparer.OrdinalIgnoreCase);
        return [.. paths
            .Select(path => Site([.. ownBy[path]], floydBy[path]))
            .OfType<AlienSite>()
            .OrderBy(s => s.WorktreePath, StringComparer.Ordinal)
            .Select((s, i) => s with { Index = i, LandedBodies = hiddenBy.GetValueOrDefault(s.WorktreePath) })];
    }

    /// <summary>The site of one path from its own aliens, in first-event order, and its Floyd if any.</summary>
    private static AlienSite? Site(List<Alien> own, IEnumerable<(FloydState State, long LastId, WorktreeKey Key)> floyds)
    {
        var floyd = floyds.Select(f => ((FloydState State, long LastId, WorktreeKey Key)?)f).SingleOrDefault();
        var listed = own.Any(a => a.IsActive) || floyd?.State is FloydState.Hunting or FloydState.AtSite;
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
}
