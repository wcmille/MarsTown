namespace MarsTown.Sound;

/// <summary>
/// Generates each sound as mono 16-bit PCM at <see cref="SampleRate"/> in memory (015 FR-006, FR-013, D2): no file, no
/// asset. A sound starts and ends at zero and stays under <see cref="Headroom"/> of full scale, so it neither clicks nor
/// clips. The same recipe always gives the same samples.
/// </summary>
public static class SoundBank
{
    public const int SampleRate = 22050;

    /// <summary>The loudest a sample may be, as a share of full scale.</summary>
    public const double Headroom = 0.6;

    /// <summary>The longest a sound may be (FR-013), and the sol rollover's (D8).</summary>
    public static readonly TimeSpan MaxLength = TimeSpan.FromSeconds(0.5);

    public static readonly TimeSpan MaxSolLength = TimeSpan.FromSeconds(1.5);

    /// <summary>The fade in and out of every segment, so each starts and ends at zero.</summary>
    private const double AttackSeconds = 0.005;

    private const double ReleaseSeconds = 0.012;

    /// <summary>The level of a full segment, under <see cref="Headroom"/>.</summary>
    private const double FullLevel = 0.55 * short.MaxValue;

    /// <summary>The samples of <paramref name="recipe"/>, its segments one after another.</summary>
    public static short[] Generate(IReadOnlyList<Tone> recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return [.. recipe.SelectMany(Segment)];
    }

    private static short[] Segment(Tone tone)
    {
        var count = Math.Max(2, (int)Math.Round(tone.Seconds * SampleRate));
        var attack = Math.Max(1, (int)(AttackSeconds * SampleRate));
        var release = Math.Max(1, (int)(ReleaseSeconds * SampleRate));
        var samples = new short[count];
        var (phase, chordPhase) = (0.0, 0.0);
        var noise = 0x2545F491u;
        for (var i = 0; i < count; i++)
        {
            var t = i / (double)SampleRate;
            var hz = tone.FromHz + ((tone.ToHz - tone.FromHz) * i / (count - 1)) + (tone.WobbleDepth * Math.Sin(2 * Math.PI * tone.WobbleHz * t));
            double value;
            if (tone.Wave == Wave.Noise)
            {
                noise = (noise * 1664525u) + 1013904223u;
                value = ((noise >> 8) / (double)(1 << 24) * 2) - 1;
            }
            else
            {
                value = Shape(tone.Wave, phase);
            }

            if (tone.ChordHz > 0)
            {
                value = (value + Math.Sin(chordPhase)) / 2;
                chordPhase += 2 * Math.PI * tone.ChordHz / SampleRate;
            }

            phase += 2 * Math.PI * hz / SampleRate;
            var envelope = Math.Min(1, Math.Min(i / (double)attack, (count - 1 - i) / (double)release)) * Math.Exp(-tone.Decay * t);
            samples[i] = (short)Math.Round(FullLevel * Math.Clamp(tone.Level, 0, 1) * envelope * value);
        }

        return samples;
    }

    private static double Shape(Wave wave, double phase) => wave switch
    {
        Wave.Square => Math.Sin(phase) >= 0 ? 1 : -1,
        Wave.Saw => (2 * ((phase / (2 * Math.PI)) - Math.Floor(phase / (2 * Math.PI)))) - 1,
        _ => Math.Sin(phase),
    };

    /// <summary>The samples of every row of <paramref name="rows"/>, by kind.</summary>
    public static IReadOnlyDictionary<SoundKind, short[]> Create(IReadOnlyList<SoundRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return rows.ToDictionary(r => r.Kind, r => Generate(r.Recipe));
    }

    /// <summary>The longest <paramref name="kind"/> may be.</summary>
    public static TimeSpan LimitOf(SoundKind kind) => kind == SoundKind.SolRollover ? MaxSolLength : MaxLength;

    /// <summary>The samples as little-endian bytes, as MonoGame's <c>SoundEffect</c> takes them.</summary>
    public static byte[] ToBytes(short[] samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var bytes = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            bytes[2 * i] = (byte)(samples[i] & 0xff);
            bytes[(2 * i) + 1] = (byte)((samples[i] >> 8) & 0xff);
        }

        return bytes;
    }
}
