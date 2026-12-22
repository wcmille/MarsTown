using MarsTown.Scene;

namespace MarsTown.Sound;

/// <summary>A history event as the sound code sees it: its id and its kind, never its text (015 edge cases).</summary>
public sealed record SoundEvent(long Id, SoundKind Kind);

/// <summary>
/// Reads the store's history rows (002 <c>marstown query --history</c>, template v2) into sound events. Only the event
/// id, the kind and the detail fields that name a kind are read; <c>message</c> and other text never are (FR-002).
/// </summary>
public static class SoundEvents
{
    /// <summary>008's successful Start new day: a <c>progress</c> row whose <c>detail.event</c> is this.</summary>
    public const string NewDayOk = "new_day_ok";

    /// <summary>The sound events of the rows, a bare array or <c>{"rows": [...]}</c>; bad input gives none.</summary>
    public static IReadOnlyList<SoundEvent> Read(string? json) => From(Ticker.Read(json));

    /// <summary>The sound events of history events the ticker already read, so the rows are parsed once.</summary>
    public static IReadOnlyList<SoundEvent> From(IReadOnlyList<TickerEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        return [.. events.SelectMany(e => KindsOf(e).Select(kind => new SoundEvent(e.Id, kind)))];
    }

    private static IEnumerable<SoundKind> KindsOf(TickerEvent e)
    {
        switch (e.Kind)
        {
            case "started":
                yield return SoundKind.AgentStarts;
                break;
            case "bug_found":
                yield return SoundKind.AlienFound;
                break;
            case "decision_request":
                yield return SoundKind.DecisionRequest;
                break;
            case "progress" when e.Event == NewDayOk:
                yield return SoundKind.SolRollover;
                break;
            case "spec_status" when e.Status == "Planned":
                yield return SoundKind.MarkPlanned;
                break;
            case "decision" when e.Refused == true:
                yield return SoundKind.WatneyDeclines;
                break;
            case "test_result":
                if (e.Results.Contains("red"))
                {
                    yield return SoundKind.TestRed;
                }

                if (e.Results.Contains("green"))
                {
                    yield return SoundKind.TestGreen;
                }

                break;
        }
    }
}
