namespace MarsTown.Desk;

/// <summary>
/// The panel's side of a desk action (T025, research R5): it calls the action with <c>confirmed: false</c> first; on
/// <c>needs_confirmation</c> it holds the question for the dialog and repeats the call with <c>confirmed: true</c> only
/// when the developer accepts. Cancel drops it. It holds only the pending call, nothing of the colony (FR-010).
/// </summary>
public sealed class DeskPanelSession
{
    private Func<bool, DeskResult>? pendingAction;

    /// <summary>The question the dialog shows; null when nothing waits for confirmation.</summary>
    public string? Pending { get; private set; }

    /// <summary>Starts an action; <paramref name="action"/> is called with the confirmed flag.</summary>
    public DeskResult Request(Func<bool, DeskResult> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Cancel();
        var result = action(false);
        if (result.Status == DeskResult.NeedsConfirmation)
        {
            pendingAction = action;
            Pending = result.Reason;
        }

        return result;
    }

    /// <summary>The developer accepted the dialog: the pending action runs confirmed. Null when none was pending.</summary>
    public DeskResult? Accept()
    {
        var action = pendingAction;
        Cancel();
        return action?.Invoke(true);
    }

    /// <summary>The developer cancelled the dialog: nothing runs.</summary>
    public void Cancel()
    {
        pendingAction = null;
        Pending = null;
    }
}
