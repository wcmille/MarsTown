using System.Diagnostics.CodeAnalysis;

namespace MarsTown.Game;

/// <summary>
/// When the session reads the colony (FR-001, performance G1): every <see cref="Every"/> from the last read begun, and at
/// once after the window gains focus. The read runs on <see cref="Work"/>; one at most is in flight, and a focus meanwhile
/// reads again once it is in. The result is taken on the game thread.
/// </summary>
/// <typeparam name="T">What one read gives.</typeparam>
public sealed class ReadSchedule<T>
{
    private TimeSpan? lastBegun;
    private bool wanted;
    private Task<T>? pending;

    public ReadSchedule(TimeSpan every) => Every = every;

    /// <summary>The time between reads.</summary>
    public TimeSpan Every { get; }

    /// <summary>Runs the reads: at once by default; the window runs them in the background (performance).</summary>
    public IWorkRunner Work { get; set; } = InlineWork.Instance;

    /// <summary>
    /// True when a read is due at <paramref name="now"/>, and then it counts as begun; <paramref name="focused"/> asks for
    /// one at once. None is due while one is in flight.
    /// </summary>
    public bool BeginIfDue(TimeSpan now, bool focused)
    {
        wanted |= focused;
        if (pending is not null || (lastBegun is TimeSpan last && now - last < Every && !wanted))
        {
            return false;
        }

        lastBegun = now;
        wanted = false;
        return true;
    }

    /// <summary>Starts <paramref name="read"/> on <see cref="Work"/>.</summary>
    public void Run(Func<T> read) => pending = Work.Run(read);

    /// <summary>The read in flight when it has finished; false while there is none or it runs. A failed read throws here.</summary>
    public bool TryTake([MaybeNullWhen(false)] out T result)
    {
        if (pending is not { IsCompleted: true } done)
        {
            result = default;
            return false;
        }

        pending = null;
        result = done.GetAwaiter().GetResult();
        return true;
    }
}
