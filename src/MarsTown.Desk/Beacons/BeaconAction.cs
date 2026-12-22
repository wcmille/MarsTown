namespace MarsTown.Desk.Beacons;

/// <summary>
/// An action the commander may take on a selected item of a beacon kind: the verb its button sends, the button's label,
/// and the desk call it makes for an actor on the item's ref, confirmed or not.
/// </summary>
public sealed record BeaconAction(string Verb, string Label, Func<DeskActions, DeskActor, string, bool, DeskResult> Run);
