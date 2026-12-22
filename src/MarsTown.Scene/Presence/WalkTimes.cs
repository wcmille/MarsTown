using System.Globalization;
using System.Runtime.CompilerServices;

namespace MarsTown.Scene;

/// <summary>
/// The start and end of a walk, read from its row's times (005 research R9); null for a time that is missing or
/// unreadable. Each walk view is parsed once: the map draws the same view many times between reads.
/// </summary>
internal static class WalkTimes
{
    private static readonly ConditionalWeakTable<WalkView, Times> Parsed = [];

    private sealed record Times(DateTimeOffset? Start, DateTimeOffset? End);

    [ThreadStatic]
    private static int parses;

    /// <summary>How many walk times this thread has parsed, so a test can count them.</summary>
    internal static int Parses => parses;

    internal static (DateTimeOffset? Start, DateTimeOffset? End) Of(WalkView walk)
    {
        var times = Parsed.GetValue(walk, w => new Times(Parse(w.StartedAt), Parse(w.EndsAt)));
        return (times.Start, times.End);
    }

    private static DateTimeOffset? Parse(string? text)
    {
        parses++;
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? time : null;
    }
}
