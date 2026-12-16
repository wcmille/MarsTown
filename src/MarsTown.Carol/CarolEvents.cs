using MarsTown.Colony.Registry;

namespace MarsTown.Carol;

/// <summary>Names of Carol's events in the colony store (contracts/carol-events.md).</summary>
public static class CarolEvents
{
    /// <summary>Carol's workplace: <c>carol: trash-area</c> in <c>docs/Agent_Workplaces.md</c>, 003's registry name (FR-003).</summary>
    public const string PlaceType = PlaceTypes.TrashArea;

    public const string Carol = "Carol";
    public const string Commander = "Commander";
    public const string ListType = "carol_list";
    public const string ApprovalType = "carol_approval";
    public const string SweepType = "carol_sweep";
}
