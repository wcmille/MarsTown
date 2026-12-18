namespace MarsTown.Scene;

/// <summary>Where an agent's place id is on the map: the building of a construction site, and the spots agents stand on.</summary>
internal static class MapPlaces
{
    private const string Site = "construction-site:";

    /// <summary>Agents with no house on the map: Watney lives in the data core.</summary>
    internal static readonly HashSet<string> NoHouse = new(StringComparer.OrdinalIgnoreCase) { "Watney" };

    /// <summary>The index of each feature by id, as the map lays the buildings out.</summary>
    internal static Dictionary<string, int> FeatureIndex(ColonyView view)
    {
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < view.Features.Count; i++)
        {
            if (view.Features[i].Id is string id)
            {
                index.TryAdd(id, i);
            }
        }

        return index;
    }

    /// <summary>The index of the drawn feature whose construction site <paramref name="place"/> is; null for any other place.</summary>
    internal static int? BuildingOf(string? place, Dictionary<string, int> features) =>
        place is not null && place.StartsWith(Site, StringComparison.Ordinal) && features.TryGetValue(place[Site.Length..], out var index) ? index : null;

    /// <summary>Where an agent stands inside building <paramref name="index"/>: the middle of its footprint.</summary>
    internal static Point2 BuildingSpot(MapFrame frame, int index)
    {
        var tile = frame.BuildingTile(index);
        return Layout.Project(tile.X + 1, tile.Y + 1);
    }

    /// <summary>The tile in front of house <paramref name="houseIndex"/> and the feet of an agent standing on it.</summary>
    /// <summary>
    /// Where a sleeper lies inside house <paramref name="houseIndex"/>: on the floor at the eaves, its body centered in
    /// the opening (005 US7, FR-017). The lying body reaches 8 pixels left and 16 right of its feet, 8 up.
    /// </summary>
    internal static (Tile Tile, Point2 Feet) HouseInside(int houseIndex)
    {
        var tile = Layout.HouseTile(houseIndex);
        var top = Layout.Project(tile.X, tile.Y);
        return (tile, new Point2(top.X - 4, top.Y + (Layout.TileHeight / 2) - AgentDrawing.HouseWallHeight + 4));
    }

    internal static (Tile Tile, Point2 Feet) HouseSpot(int houseIndex)
    {
        var house = Layout.HouseTile(houseIndex);
        var tile = new Tile(house.X, house.Y + 1);
        var top = Layout.Project(tile.X, tile.Y);
        return (tile, top with { Y = top.Y + (Layout.TileHeight / 2) });
    }
}
