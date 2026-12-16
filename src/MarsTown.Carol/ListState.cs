namespace MarsTown.Carol;

/// <summary>The developer's approval of a list (contracts/carol-events.md event 2).</summary>
public sealed record CarolApproval(long EventId, long ListId, IReadOnlyList<string> Overrides);

/// <summary>Carol's sweep start (<see cref="Done"/> false) or report (contracts/carol-events.md event 3).</summary>
public sealed record CarolSweep(long EventId, long ListId, bool Done, IReadOnlyList<string> Removed, IReadOnlyList<SweepFailure> Failed);

/// <summary>An item Carol could not remove, and why.</summary>
public sealed record SweepFailure(string Name, string Reason);

/// <summary>Carol's events, oldest first.</summary>
public sealed record CarolHistory(IReadOnlyList<CarolList> Lists, IReadOnlyList<CarolApproval> Approvals, IReadOnlyList<CarolSweep> Sweeps);

/// <summary>The state of Carol's latest list (data-model.md "List state").</summary>
public static class ListState
{
    public const string None = "none";
    public const string AwaitingApproval = "awaiting_approval";
    public const string Stale = "stale";
    public const string Approved = "approved";
    public const string Sweeping = "sweeping";
    public const string Swept = "swept";

    /// <summary>
    /// The state of the latest list. Approvals and sweeps of older lists are ignored; an approved list is never stale
    /// (Carol rechecks each item before removing it, research R4); while Carol sweeps, an empty repo is still sweeping.
    /// </summary>
    public static string Of(CarolHistory history, string fingerprint, int itemCount)
    {
        if (history.Lists.Count == 0)
        {
            return None;
        }

        var list = history.Lists[^1].Id;
        var sweeps = history.Sweeps.Where(s => s.ListId == list).ToList();
        if (sweeps.Any(s => s.Done))
        {
            return itemCount == 0 ? None : Swept;
        }

        if (sweeps.Count > 0)
        {
            return Sweeping;
        }

        if (itemCount == 0)
        {
            return None;
        }

        if (history.Approvals.Any(a => a.ListId == list))
        {
            return Approved;
        }

        return history.Lists[^1].Fingerprint == fingerprint ? AwaitingApproval : Stale;
    }
}
