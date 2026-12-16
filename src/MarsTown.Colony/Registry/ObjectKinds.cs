namespace MarsTown.Colony.Registry;

/// <summary>The map-object kinds: stable names (FR-006). <c>alien</c>, <c>greenhouse</c> and <c>beacon</c> are derived by later features.</summary>
public static class ObjectKinds
{
    public const string Building = "building";
    public const string House = "house";
    public const string Agent = "agent";
    public const string Alien = "alien";
    public const string TrashItem = "trash-item";
    public const string Greenhouse = "greenhouse";
    public const string Beacon = "beacon";
    public const string ColonyCenter = "colony-center";
    public const string DataCore = "data-core";

    public static IReadOnlyList<string> All { get; } =
    [
        Building, House, Agent, Alien, TrashItem, Greenhouse, Beacon, ColonyCenter, DataCore,
    ];
}
