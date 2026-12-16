namespace MarsTown.Store.Tests.Harness;

/// <summary>A clock the test sets; it never moves on its own.</summary>
public sealed class TestClock(DateTimeOffset start) : IClock
{
    public static readonly DateTimeOffset DefaultStart = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    public TestClock() : this(DefaultStart) { }

    public DateTimeOffset UtcNow { get; set; } = start;

    public void Advance(TimeSpan by) => UtcNow += by;
}
