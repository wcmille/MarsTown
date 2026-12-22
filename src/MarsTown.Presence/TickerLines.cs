using System.Text.Json.Nodes;

namespace MarsTown.Presence;

/// <summary>The kinds of presence ticker line (FR-014).</summary>
public enum TickerKind
{
    Arrival,
    Departure,
    Expiry,
}

/// <summary>A ticker line for 004 (contracts/presence-library.md, ticker line shape).</summary>
public sealed record TickerLine(string Source, TickerKind Kind, string Text)
{
    public JsonObject ToJson() => new()
    {
        ["source"] = Source,
        ["kind"] = Kind.ToString().ToLowerInvariant(),
        ["text"] = Text,
    };
}

/// <summary>Ticker lines from two snapshots (research R8). The UI keeps the previous snapshot; this keeps none.</summary>
public static class TickerLines
{
    /// <summary>
    /// For each agent and worktree: leaving a place gives a departure, or an expiry when the agent walks home
    /// because it went quiet; reaching a place gives an arrival. Text is built from fixed templates, the agent's
    /// label and the place id, never from report text (FR-011). An anonymous agent's line starts with "Helper", and
    /// more than three anonymous arrivals in one refresh fold into one line (017 FR-013, D7).
    /// </summary>
    public static IReadOnlyList<TickerLine> Diff(PresenceSnapshot previous, PresenceSnapshot next)
    {
        var before = previous.Rows.ToDictionary(Key);
        var after = next.Rows.ToDictionary(Key);
        var (skipPrevious, skipNext) = IdleWorktreeSwaps(previous.Rows, next.Rows, before, after);
        var leaving = new List<TickerLine>();
        foreach (var row in previous.Rows)
        {
            var key = Key(row);
            if (skipPrevious.Contains(key))
            {
                continue;
            }

            var now = after.GetValueOrDefault(key);
            if (At(row) is { } place && At(now) != place)
            {
                leaving.Add((now?.Walk?.Reason == WalkReason.Expiry, row.Anonymous) switch
                {
                    (true, false) => new TickerLine(row.Agent, TickerKind.Expiry, $"{Label(row, now)} went quiet and walks home from {place}"),
                    (true, true) => new TickerLine(row.Agent, TickerKind.Expiry, $"{Helper}{Label(row, now)} went quiet and leaves {place}"),
                    _ => new TickerLine(row.Agent, TickerKind.Departure, $"{(row.Anonymous ? Helper : "")}{Label(row, now)} left {place}"),
                });
            }
        }

        var arrived = next.Rows
            .Where(row => !skipNext.Contains(Key(row)))
            .Where(row => At(row) is { } place && At(before.GetValueOrDefault(Key(row))) != place)
            .ToList();
        var helpers = arrived.Count(row => row.Anonymous);
        var fold = helpers > MaxHelperArrivalLines;
        var arriving = arrived
            .Where(row => !(fold && row.Anonymous))
            .Select(row => new TickerLine(row.Agent, TickerKind.Arrival, $"{(row.Anonymous ? Helper : "")}{row.Label} arrived at {At(row)}"))
            .ToList();
        if (fold)
        {
            arriving.Add(new TickerLine(AnonymousAgents.NoName, TickerKind.Arrival, $"{helpers} helpers arrived"));
        }

        return [.. leaving, .. arriving];
    }

    /// <summary>The start of every anonymous agent's line (017 FR-013), so a helper never reads as a named agent.</summary>
    public const string Helper = "Helper ";

    /// <summary>More anonymous arrivals than this in one refresh fold into one line (017 D7).</summary>
    public const int MaxHelperArrivalLines = 3;

    private static (HashSet<(string Agent, string? Worktree, string? Instance)> Previous, HashSet<(string Agent, string? Worktree, string? Instance)> Next) IdleWorktreeSwaps(
        IReadOnlyList<PresenceRow> previous,
        IReadOnlyList<PresenceRow> next,
        Dictionary<(string Agent, string? Worktree, string? Instance), PresenceRow> before,
        Dictionary<(string Agent, string? Worktree, string? Instance), PresenceRow> after)
    {
        var skipPrevious = new HashSet<(string Agent, string? Worktree, string? Instance)>();
        var skipNext = new HashSet<(string Agent, string? Worktree, string? Instance)>();
        foreach (var row in previous)
        {
            var prevKey = Key(row);
            if (after.ContainsKey(prevKey) || At(row) is not { } place)
            {
                continue;
            }

            var match = next.FirstOrDefault(candidate =>
                candidate.Agent == row.Agent
                && At(candidate) == place
                && !before.ContainsKey(Key(candidate))
                && !skipNext.Contains(Key(candidate))
                && (row.WorktreePath is null) != (candidate.WorktreePath is null));
            if (match is not null)
            {
                skipPrevious.Add(prevKey);
                skipNext.Add(Key(match));
            }
        }

        return (skipPrevious, skipNext);
    }

    private static (string Agent, string? Worktree, string? Instance) Key(PresenceRow row) => (row.Agent, row.WorktreePath?.ToUpperInvariant(), row.InstanceId);

    /// <summary>The place where the row's agent is, working or waiting; null when it is walking or at its house.</summary>
    private static string? At(PresenceRow? row) =>
        row is { State: AgentState.Working or AgentState.WaitingForDecision } ? row.Place : null;

    private static string Label(PresenceRow previous, PresenceRow? next) => next?.Label ?? previous.Label;
}
