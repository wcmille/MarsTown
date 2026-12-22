namespace MarsTown.Store;

/// <summary>Filters for the event history; all optional, combined with AND.</summary>
public sealed record HistoryFilter
{
    public string? Agent { get; init; }

    public string? Actor { get; init; }

    public string? Worktree { get; init; }

    public string? Branch { get; init; }

    public string? Feature { get; init; }

    public string? PlaceType { get; init; }

    public string? Kind { get; init; }

    /// <summary>Events recorded at or after this time.</summary>
    public DateTimeOffset? Since { get; init; }

    /// <summary>Events recorded before this time.</summary>
    public DateTimeOffset? Until { get; init; }

    /// <summary>Only the events with these ids; an empty list matches none. Null does not filter by id.</summary>
    public IReadOnlyCollection<long>? EventIds { get; init; }

    /// <summary>Only the latest this many matching events, still oldest first; null reads them all.</summary>
    public int? Limit { get; init; }
}
