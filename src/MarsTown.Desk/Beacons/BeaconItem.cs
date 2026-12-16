namespace MarsTown.Desk.Beacons;

/// <summary>One waiting thing on a beacon (data-model.md BeaconItem, research R6). All text is data (FR-012).</summary>
/// <param name="Ref">What an action names to act on it: a spec directory name, a question or request event id.</param>
/// <param name="Subject">The one-line list text: a spec directory name, a shortened question, a branch name.</param>
/// <param name="RaisedBy">Who raised it: an agent name, or "spec file" when no event names one.</param>
/// <param name="RaisedAt">When it was raised, ISO 8601 UTC as the store writes it; null when unknown.</param>
/// <param name="Deferred">True for a merge item the commander deferred; it stays on the beacon.</param>
/// <param name="Text">The full text, shown on selection.</param>
/// <param name="Note">A remark on the item, such as a spec shown as Draft because it has no status line.</param>
public sealed record BeaconItem(string Ref, string Subject, string RaisedBy, string? RaisedAt, bool Deferred, string Text, string? Note = null);
