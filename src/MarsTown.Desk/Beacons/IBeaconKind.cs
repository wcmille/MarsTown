namespace MarsTown.Desk.Beacons;

/// <summary>A named type of waiting item with a way to list its items (FR-001, research R6).</summary>
public interface IBeaconKind
{
    /// <summary>The kind's name in the desk JSON, for example <c>draft-spec</c>.</summary>
    string Name { get; }

    /// <summary>The label shown on the desk, for example "Draft specs".</summary>
    string Label { get; }

    /// <summary>The items waiting now; empty when none.</summary>
    IReadOnlyList<BeaconItem> List(DeskContext context);
}
