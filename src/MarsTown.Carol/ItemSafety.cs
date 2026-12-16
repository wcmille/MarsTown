namespace MarsTown.Carol;

/// <summary>What git facts say about removing an item: safe, or the guard's class (keep or ask) and why.</summary>
public sealed record Safety(bool SafeToRemove, string? Class, string Reason)
{
    public static Safety Safe { get; } = new(true, null, string.Empty);
}

/// <summary>
/// The guard of research R5 (FR-006): a locked item or one a working agent is in is keep; else an unmerged or dirty
/// one is ask, naming what would be lost; else it is safe to remove.
/// </summary>
public static class ItemSafety
{
    public const string Remove = "remove";
    public const string Keep = "keep";
    public const string Ask = "ask";

    public static Safety Of(TrashEntry entry, string? inUseBy)
    {
        if (entry.Locked is { } locked)
        {
            return new Safety(false, Keep, "locked: " + locked);
        }

        if (inUseBy is not null)
        {
            return new Safety(false, Keep, "in use by " + inUseBy);
        }

        if (!entry.Merged)
        {
            return new Safety(false, Ask, entry.UnmergedCommits.Count == 0
                ? "not merged into the default branch"
                : $"{entry.UnmergedCommits.Count} commits not in main: {string.Join("; ", entry.UnmergedCommits)}");
        }

        return entry.DirtyFiles.Count > 0
            ? new Safety(false, Ask, "uncommitted files: " + string.Join(", ", entry.DirtyFiles))
            : Safety.Safe;
    }

    /// <summary>
    /// The class shown for an item Carol listed: the more careful of hers and the guard's (keep, then ask, then remove),
    /// with the guard's reason when it lowered hers.
    /// </summary>
    public static (string Class, string Reason, bool Overridden) Shown(string carolClass, string carolReason, Safety safety)
    {
        if (safety.Class is { } guard && Care(guard) > Care(carolClass))
        {
            return (guard, safety.Reason, true);
        }

        return (carolClass, carolReason, false);
    }

    private static int Care(string cls) => cls switch
    {
        Keep => 2,
        Ask => 1,
        _ => 0,
    };
}
