namespace MarsTown.Sound;

/// <summary>The colony events that can have a sound, in the order of the spec's candidate table (015 FR-014).</summary>
public enum SoundKind
{
    AgentStarts,
    TaskComplete,
    FeatureDone,
    AlienFound,
    AlienDies,
    DecisionRequest,
    TestRed,
    TestGreen,
    SolRollover,
    MarkPlanned,
    TrashPiles,
    WatneyDeclines,
    HouseChanges,
}

/// <summary>The shape of a generated tone.</summary>
public enum Wave
{
    Sine,
    Square,
    Saw,
    Noise,
}

/// <summary>
/// One segment of a generated sound: a wave sliding from <see cref="FromHz"/> to <see cref="ToHz"/> over
/// <see cref="Seconds"/>, with an optional wobble (vibrato), a second sine for a chord and an exponential decay.
/// </summary>
public sealed record Tone(Wave Wave, double FromHz, double ToHz, double Seconds)
{
    /// <summary>The wobble's rate in Hz; 0 for none.</summary>
    public double WobbleHz { get; init; }

    /// <summary>How far the wobble moves the pitch, in Hz.</summary>
    public double WobbleDepth { get; init; }

    /// <summary>A second sine played with the first, for a chord; 0 for none.</summary>
    public double ChordHz { get; init; }

    /// <summary>The decay rate per second (the level falls as e^(-decay t)); 0 holds the level.</summary>
    public double Decay { get; init; }

    /// <summary>The segment's loudness, 0 to 1, before the bank's headroom.</summary>
    public double Level { get; init; } = 1;
}

/// <summary>One row of the table: the kind, the event in words, its sound character, its recipe and whether it sounds (D1).</summary>
public sealed record SoundRow(SoundKind Kind, string Event, string Character, IReadOnlyList<Tone> Recipe, bool Enabled);

/// <summary>
/// The event-kind-to-sound table (015 FR-014): one row per kind, in the spec's order, which is also the priority when
/// more kinds are new in one frame than may sound. The developer changes sounds here, not in the decider.
/// </summary>
public static class SoundTable
{
    /// <summary>The spec's candidate table with D1: rows 1 to 9 sound, rows 10 to 13 are kept but off.</summary>
    public static IReadOnlyList<SoundRow> Default { get; } =
    [
        new(SoundKind.AgentStarts, "An agent starts work", "Soft short blip, mid pitch", [new Tone(Wave.Sine, 440, 440, 0.12) { Decay = 12 }], true),
        new(SoundKind.TaskComplete, "A feature task completes", "Bright two-note up ding", [new Tone(Wave.Sine, 660, 660, 0.1), new Tone(Wave.Sine, 880, 880, 0.1) { Decay = 8 }], true),
        new(SoundKind.FeatureDone, "A feature reaches done", "Short rising three-note fanfare", [new Tone(Wave.Square, 523, 523, 0.15) { Level = 0.35 }, new Tone(Wave.Square, 659, 659, 0.15) { Level = 0.35 }, new Tone(Wave.Square, 784, 784, 0.15) { Level = 0.35, Decay = 4 }], true),
        new(SoundKind.AlienFound, "An alien (bug) is found", "Warbling alarm blip", [new Tone(Wave.Sine, 600, 600, 0.3) { WobbleHz = 12, WobbleDepth = 80 }], true),
        new(SoundKind.AlienDies, "An alien dies (fix lands)", "Quick falling zap plus pop", [new Tone(Wave.Sine, 900, 200, 0.2), new Tone(Wave.Noise, 0, 0, 0.05) { Level = 0.5, Decay = 40 }], true),
        new(SoundKind.DecisionRequest, "A decision request appears", "Gentle two-tone doorbell", [new Tone(Wave.Sine, 784, 784, 0.15) { Decay = 3 }, new Tone(Wave.Sine, 587, 587, 0.15) { Decay = 6 }], true),
        new(SoundKind.TestRed, "A test goes red", "Low falling buzz", [new Tone(Wave.Saw, 220, 140, 0.3) { Level = 0.5 }], true),
        new(SoundKind.TestGreen, "A test goes green", "High rising chirp", [new Tone(Wave.Sine, 600, 1000, 0.2)], true),
        new(SoundKind.SolRollover, "A sol rolls over", "Soft low chime, longer", [new Tone(Wave.Sine, 262, 262, 1.0) { ChordHz = 392, Decay = 3 }], true),
        new(SoundKind.MarkPlanned, "Mark Planned (the developer's action)", "Short confirming click-tone", [new Tone(Wave.Square, 1000, 1000, 0.1) { Level = 0.3 }], false),
        new(SoundKind.TrashPiles, "Trash piles up (Carol)", "Dull thud", [new Tone(Wave.Noise, 0, 0, 0.15) { Level = 0.6, Decay = 20 }], false),
        new(SoundKind.WatneyDeclines, "Watney declines an action", "Short low nope", [new Tone(Wave.Square, 180, 180, 0.15) { Level = 0.35 }], false),
        new(SoundKind.HouseChanges, "A house is built or demolished", "Soft thump", [new Tone(Wave.Sine, 110, 110, 0.2) { Decay = 15 }], false),
    ];

    /// <summary>The row of <paramref name="kind"/> in <paramref name="rows"/>.</summary>
    public static SoundRow Row(this IReadOnlyList<SoundRow> rows, SoundKind kind)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return rows.First(r => r.Kind == kind);
    }
}
