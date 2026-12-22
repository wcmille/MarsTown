using MarsTown.Presence;
using MarsTown.Scene;
using TickerLine = MarsTown.Scene.TickerLine;

namespace MarsTown.Game;

/// <summary>
/// The ticker lines a session adds to the colony's own: the arrival, departure and expiry lines diffed from one presence
/// snapshot to the next (005 FR-014) and Watney's notes (016 FR-023). Each kind keeps its last <see cref="Ticker.MaxLines"/>.
/// The previous snapshot is kept here, in the UI, not in the presence library (research R8).
/// </summary>
public sealed class SessionTicker
{
    private readonly List<TickerLine> presenceLines = [];
    private readonly List<TickerLine> notes = [];
    private PresenceSnapshot? previousPresence;

    /// <summary>Diffs <paramref name="next"/> with the previous snapshot and keeps the lines; true when it added one.</summary>
    public bool ReadPresence(PresenceSnapshot next)
    {
        ArgumentNullException.ThrowIfNull(next);
        var added = false;
        if (previousPresence is not null)
        {
            var at = Store.ColonyStore.FormatTime(next.At);
            var count = presenceLines.Count;
            presenceLines.AddRange(TickerLines.Diff(previousPresence, next).Select(l => new TickerLine(l.Source, at, l.Text, false)));
            added = presenceLines.Count > count;
            if (presenceLines.Count > Ticker.MaxLines)
            {
                presenceLines.RemoveRange(0, presenceLines.Count - Ticker.MaxLines);
            }
        }

        previousPresence = next;
        return added;
    }

    /// <summary>Adds a line from Watney made at <paramref name="at"/>.</summary>
    public void AddNote(string text, DateTimeOffset at)
    {
        notes.Add(new TickerLine(Ticker.Watney, Store.ColonyStore.FormatTime(at), text, true));
        if (notes.Count > Ticker.MaxLines)
        {
            notes.RemoveAt(0);
        }
    }

    /// <summary>
    /// <paramref name="lines"/> with these lines among them by time, the last <see cref="Ticker.MaxLines"/>; lines without a
    /// time (warnings) stay first. With no lines of its own, <paramref name="lines"/> itself.
    /// </summary>
    /// <remarks>The merge cuts to the last lines anyway, so each kind's own limit only bounds memory.</remarks>
    public IReadOnlyList<TickerLine> Merge(IReadOnlyList<TickerLine> lines) =>
        presenceLines.Count + notes.Count == 0 ? lines : [.. lines.Concat(presenceLines).Concat(notes).OrderBy(l => l.Time, StringComparer.Ordinal).TakeLast(Ticker.MaxLines)];
}
