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
    internal static Point2 BuildingSpot(MapFrame frame, int index) => frame.Center(frame.BuildingTile(index), Layout.BuildingSize);

    /// <summary>
    /// Where the <paramref name="k"/>-th of <paramref name="count"/> agents at a place stands (005 FR-025 to FR-027): a
    /// grid of ground points within <paramref name="reach"/> tiles of the middle of the footprint, moved with
    /// <paramref name="lone"/>, the spot of an agent alone there, which one agent keeps.
    /// </summary>
    internal static Point2 Spread(MapFrame frame, Tile tile, int size, Point2 lone, double reach, int k, int count)
    {
        if (count <= 1)
        {
            return lone;
        }

        var columns = (int)Math.Ceiling(Math.Sqrt(count));
        var rows = (count + columns - 1) / columns;
        double Offset(int i, int of) => reach * ((((2 * i) + 1) / (double)of) - 1);
        var (x, y) = (tile.X + (size / 2.0), tile.Y + (size / 2.0));
        var (middle, spot) = (frame.Project(x, y), frame.Project(x + Offset(k % columns, columns), y + Offset(k / columns, rows)));
        return new Point2(lone.X + spot.X - middle.X, lone.Y + spot.Y - middle.Y);
    }

    /// <summary>
    /// Where a sleeper lies inside house <paramref name="houseIndex"/>: on the floor at the eaves, its body centered in
    /// the opening (005 US7, FR-017). The lying body reaches 8 pixels left and 16 right of its feet, 8 up.
    /// </summary>
    internal static (Tile Tile, Point2 Feet) HouseInside(MapFrame frame, int houseIndex)
    {
        var tile = Layout.HouseTile(houseIndex);
        var center = frame.Center(tile, 1);
        return (tile, new Point2(center.X - 4, center.Y - AgentDrawing.HouseWallHeight + 4));
    }

    /// <summary>The tile in front of house <paramref name="houseIndex"/> and the feet of an agent standing on it.</summary>
    internal static (Tile Tile, Point2 Feet) HouseSpot(MapFrame frame, int houseIndex)
    {
        var house = Layout.HouseTile(houseIndex);
        var tile = new Tile(house.X, house.Y + 1);
        return (tile, frame.Center(tile, 1));
    }
}
