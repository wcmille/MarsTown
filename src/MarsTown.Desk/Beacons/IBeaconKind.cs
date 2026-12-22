using System.Text.Json.Nodes;

namespace MarsTown.Desk.Beacons;

/// <summary>A named type of waiting item with a way to list its items (FR-001, research R6).</summary>
public interface IBeaconKind
{
    /// <summary>The kind's name in the desk JSON, for example <c>draft-spec</c>.</summary>
    string Name { get; }

    /// <summary>The label shown on the desk, for example "Draft specs".</summary>
    string Label { get; }

    /// <summary>The place id the kind's beacon floats over on the map (FR-014): Watney's data core unless the kind names its own.</summary>
    string Place => DataCore;

    /// <summary>The place id of Watney's data core, where every kind that names no place floats.</summary>
    const string DataCore = "data-core";

    /// <summary>The items waiting now; empty when none.</summary>
    IReadOnlyList<BeaconItem> List(DeskContext context);

    /// <summary>The label of the beacon showing <paramref name="items"/> (feature 014's "Xavier: 2"); <see cref="Label"/> by default.</summary>
    string LabelFor(IReadOnlyList<BeaconItem> items) => Label;

    /// <summary>Fields a kind adds to its beacon after the items (feature 010's list state); none by default.</summary>
    IReadOnlyList<KeyValuePair<string, JsonNode?>> Fields(DeskContext context) => [];

    /// <summary>The actions the commander may take on a selected item, in button order; none by default.</summary>
    IReadOnlyList<BeaconAction> Actions => [];
}
