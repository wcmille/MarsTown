namespace MarsTown.Sound.Tests;

/// <summary>015 FR-006, FR-007, FR-012, FR-013, SC-004, D2, D8: the generated PCM tested as data.</summary>
public sealed class SoundBankTests
{
    private static readonly IReadOnlyDictionary<SoundKind, short[]> Bank = SoundBank.Create(SoundTable.Default);

    public static TheoryData<SoundKind> Kinds() => [.. Enum.GetValues<SoundKind>()];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Each_sound_is_loud_enough_does_not_clip_and_starts_and_ends_at_zero(SoundKind kind)
    {
        var samples = Bank[kind];
        Assert.NotEmpty(samples);
        Assert.Equal(0, samples[0]);
        Assert.Equal(0, samples[^1]);
        var peak = samples.Max(s => Math.Abs((int)s));
        Assert.InRange(peak, 0.1 * short.MaxValue, SoundBank.Headroom * short.MaxValue);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Each_sound_is_within_its_length(SoundKind kind)
    {
        var seconds = Bank[kind].Length / (double)SoundBank.SampleRate;
        Assert.InRange(seconds, 0.05, SoundBank.LimitOf(kind).TotalSeconds);
    }

    [Fact]
    public void The_sol_rollover_may_be_longer_and_the_others_may_not()
    {
        Assert.Equal(TimeSpan.FromSeconds(1.5), SoundBank.LimitOf(SoundKind.SolRollover));
        Assert.Equal(TimeSpan.FromSeconds(0.5), SoundBank.LimitOf(SoundKind.TestRed));
        Assert.True(Bank[SoundKind.SolRollover].Length > SoundBank.SampleRate / 2);
    }

    [Fact]
    public void No_two_kinds_sound_the_same()
    {
        var kinds = Enum.GetValues<SoundKind>();
        foreach (var a in kinds)
        {
            foreach (var b in kinds.Where(b => b > a))
            {
                Assert.False(Bank[a].SequenceEqual(Bank[b]), $"{a} and {b} are the same");
            }
        }
    }

    [Fact]
    public void The_same_recipe_always_gives_the_same_samples()
    {
        Assert.All(SoundTable.Default, r => Assert.Equal(Bank[r.Kind], SoundBank.Generate(r.Recipe)));
    }

    [Fact]
    public void Green_rises_and_red_falls()
    {
        // FR-007 and US1 sc.5: the pair differs by pitch direction, not only by pitch level.
        var (greenStart, greenEnd) = Pitch(Bank[SoundKind.TestGreen]);
        var (redStart, redEnd) = Pitch(Bank[SoundKind.TestRed]);
        Assert.True(greenEnd > greenStart * 1.2, $"green {greenStart} to {greenEnd}");
        Assert.True(redEnd < redStart / 1.2, $"red {redStart} to {redEnd}");
    }

    [Fact]
    public void Bytes_are_16_bit_little_endian()
    {
        Assert.Equal([0x00, 0x00, 0x34, 0x12, 0xff, 0xff, 0x00, 0x80], SoundBank.ToBytes([0, 0x1234, -1, short.MinValue]));
    }

    /// <summary>Zero crossings per second in the first and the last quarter: a rough pitch at each end.</summary>
    private static (double Start, double End) Pitch(short[] samples)
    {
        var quarter = samples.Length / 4;
        double Rate(int from)
        {
            var crossings = 0;
            for (var i = from + 1; i < from + quarter; i++)
            {
                if ((samples[i - 1] < 0) != (samples[i] < 0))
                {
                    crossings++;
                }
            }

            return crossings * SoundBank.SampleRate / (2.0 * quarter);
        }

        return (Rate(0), Rate(samples.Length - quarter - 1));
    }
}
