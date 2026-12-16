namespace MarsTown.Farm.Days;

/// <summary>What Start new day did (data-model.md "New-day outcome").</summary>
public enum NewDayResult
{
    StartedOk,
    FailedCodeMetrics,
    Refused,
    AlreadyRunning,
    SnapshotWriteFailed,
}

/// <summary>The outcome: the result, the sol written (on success), and the message lines shown to the developer.</summary>
public sealed record NewDayOutcome(NewDayResult Result, int? Sol, IReadOnlyList<string> Messages);
