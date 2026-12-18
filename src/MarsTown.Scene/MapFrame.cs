namespace MarsTown.Scene;

/// <summary>How one scene lays out the map: the buildings in a line along tx (004 FR-029).</summary>
internal readonly record struct MapFrame(int PerRow)
{
    public Tile BuildingTile(int index) => Layout.BuildingTile(index, PerRow);

    public Tile AlienSiteTile(int index) => Layout.AlienSiteTile(index, PerRow);

    public int FarmDepth(int buildingCount) => Layout.FarmDepth(buildingCount, PerRow);

    /// <summary>The frame of a map with no houses past the sixth.</summary>
    public static MapFrame Default => new(Layout.MinBuildingsPerRow);
}
