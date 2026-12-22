namespace MarsTown.Sound;

/// <summary>
/// What one colony read gives the decider: the history events, the colony facts (null when there is no colony to read)
/// and whether it is a replay of past states (013's time-lapse), which never sounds (FR-011).
/// </summary>
public sealed record SoundFrame(IReadOnlyList<SoundEvent> Events, SoundFacts? Facts, bool Replay = false);

/// <summary>
/// The pure sound decider (015 FR-003 to FR-005, FR-011, D3): which kinds sound for a frame. The first frame after
/// construction or <see cref="Reset"/> marks the history seen and sounds nothing; later frames sound each new event's
/// kind once, merged per kind, at most <see cref="MaxPerFrame"/>, and not within <see cref="MinGap"/> of the same kind.
/// The surplus is dropped, never queued. It touches no device and keeps no text.
/// </summary>
public sealed class SoundDecider(IReadOnlyList<SoundRow> table)
{
    public const int MaxPerFrame = 3;

    public static readonly TimeSpan MinGap = TimeSpan.FromMilliseconds(250);

    private readonly IReadOnlyList<SoundRow> table = table ?? throw new ArgumentNullException(nameof(table));

    /// <summary>A decider over the default table.</summary>
    public SoundDecider()
        : this(SoundTable.Default)
    {
    }

    private readonly Dictionary<SoundKind, TimeSpan> lastPlayed = [];
    private bool opened;
    private long lastSeen = long.MinValue;
    private SoundFacts? lastFacts;

    /// <summary>The kinds to play for <paramref name="frame"/> at game time <paramref name="now"/>, in table order.</summary>
    public IReadOnlyList<SoundKind> Decide(SoundFrame frame, TimeSpan now)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var fresh = frame.Events.Where(e => e.Id > lastSeen).Select(e => e.Kind).ToList();
        if (frame.Events.Count > 0)
        {
            lastSeen = Math.Max(lastSeen, frame.Events.Max(e => e.Id));
        }

        if (!opened || frame.Replay)
        {
            // An opening marks the history and the facts seen; a replay shows past states, so the next live frame
            // starts from its own facts (FR-004, FR-011).
            lastFacts = frame.Replay ? null : frame.Facts;
            opened = true;
            return [];
        }

        fresh.AddRange(SoundFacts.Changes(lastFacts, frame.Facts));
        lastFacts = frame.Facts;
        var chosen = table
            .Where(row => row.Enabled && fresh.Contains(row.Kind))
            .Select(row => row.Kind)
            .Where(kind => !lastPlayed.TryGetValue(kind, out var at) || now - at >= MinGap)
            .Take(MaxPerFrame)
            .ToList();
        foreach (var kind in chosen)
        {
            lastPlayed[kind] = now;
        }

        return chosen;
    }

    /// <summary>Forgets everything: the next frame is an opening (a project opened or switched).</summary>
    public void Reset()
    {
        opened = false;
        lastSeen = long.MinValue;
        lastFacts = null;
        lastPlayed.Clear();
    }
}
