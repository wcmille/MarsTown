namespace MarsTown.Desk.Beacons;

/// <summary>One waiting thing on a beacon (data-model.md BeaconItem, research R6).</summary>
/// <param name="Subject">What it is: a spec directory name, a question, a branch name. Shown as text only (FR-012).</param>
/// <param name="RaisedBy">Who raised it: an agent name, or "spec file" when no event names one.</param>
/// <param name="RaisedAt">When it was raised, ISO 8601 UTC as the store writes it; null when unknown.</param>
/// <param name="Deferred">True for a merge item the commander deferred; it stays on the beacon.</param>
/// <param name="Text">The full text (a long question is shortened in the list and shown in full on selection).</param>
public sealed record BeaconItem(string Subject, string RaisedBy, string? RaisedAt, bool Deferred, string Text);
