namespace MarsTown.Scene;

/// <summary>Houses, unreadable houses and agent figures.</summary>
public static partial class SceneBuilder
{
    private const int HouseWallHeight = 20;
    private const int HouseRoofHeight = 14;

    private static readonly HashSet<string> NoHouse = new(StringComparer.OrdinalIgnoreCase) { "Watney" };

    /// <summary>
    /// Where each drawn agent is: the index of the feature whose construction site it is at, or null for at its house.
    /// Agents with no house that are not at a building are not drawn (colony-input.md rules).
    /// </summary>
    private static List<(int AgentIndex, int? Building, int HouseIndex)> AgentPlaces(ColonyView view, List<AgentView> housed)
    {
        var featureIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < view.Features.Count; i++)
        {
            if (view.Features[i].Id is string id)
            {
                featureIndex.TryAdd(id, i);
            }
        }

        var places = new List<(int, int?, int)>();
        for (var agentIndex = 0; agentIndex < view.Agents.Count; agentIndex++)
        {
            var agent = view.Agents[agentIndex];
            if (NoHouse.Contains(agent.Name))
            {
                continue;
            }

            const string site = "construction-site:";
            int? at = agent.Place is string place && place.StartsWith(site, StringComparison.Ordinal)
                && featureIndex.TryGetValue(place[site.Length..], out var index) ? index : null;
            var houseIndex = housed.FindIndex(h => ReferenceEquals(h, agent));
            if (at is not null || houseIndex >= 0)
            {
                places.Add((agentIndex, at, houseIndex));
            }
        }

        return places;
    }

    /// <summary>The agent placeholder figure, inside the building it works at or in front of its house.</summary>
    private static MapObject AgentFigure(AgentView agent, int agentIndex, int? buildingIndex, int houseIndex)
    {
        var id = "agent:" + agent.Name.ToLowerInvariant();
        MapObject o;
        Point2 feet;
        if (buildingIndex is int b)
        {
            o = new MapObject(id, "agent", Layout.BuildingTile(b), BuildingSize, rank: 1);
            feet = Layout.Project(o.Tile.X + 1, o.Tile.Y + 1);
        }
        else
        {
            var house = Layout.HouseTile(houseIndex);
            o = new MapObject(id, "agent", new Tile(house.X, house.Y + 1), 1, rank: 1);
            feet = Layout.Project(o.Tile.X, o.Tile.Y) with { Y = Layout.Project(o.Tile.X, o.Tile.Y).Y + (Layout.TileHeight / 2) };
        }

        var color = Palette.Agent(agent.Name, agentIndex);
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet, 8, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        o.Body.Polygon("agent", Rect(feet.X - 6, feet.Y - 15, 12, 13), Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X, feet.Y - 20), 6, 6), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Polygon("agent_visor", Shapes.Ellipse(new Point2(feet.X + 1, feet.Y - 20), 4, 3), Fill.Solid, Palette.Visor, Palette.Visor);
        o.Body.Text("agent_initial", agent.Name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 12), 1, Palette.Visor);
        return o;
    }

    private static IEnumerable<MapObject> Houses(List<AgentView> withHouse, bool stale)
    {
        var labels = Layout.UniqueLabels(withHouse.Select(a => a.Name).ToList());
        for (var i = 0; i < withHouse.Count; i++)
        {
            yield return House(withHouse[i], labels[i], i, stale);
        }
    }

    private static MapObject House(AgentView agent, string label, int index, bool stale)
    {
        var o = new MapObject(agent.House!, "house", Layout.HouseTile(index), 1);
        var color = Palette.Agent(agent.Name, index);
        var walls = new BoxColors(Palette.Shade(color, 75), Palette.Shade(color, 60), Palette.Shade(color, 45), Palette.Edge);
        o.Body.Walls("wall", o.Tile, 1, 0, HouseWallHeight, walls, Fill.Solid);

        var low = Shapes.Diamond(o.Tile, 1, 0);
        var doorBottom = new Point2((low[3].X + (2 * low[2].X)) / 3, (low[3].Y + (2 * low[2].Y)) / 3);
        var doorStart = new Point2((low[3].X + low[2].X) / 2, (low[3].Y + low[2].Y) / 2);
        o.Body.Polygon("door", [doorStart, doorBottom, doorBottom with { Y = doorBottom.Y - 12 }, doorStart with { Y = doorStart.Y - 12 }], Fill.Solid, Palette.Door, Palette.Door);

        var eaves = Shapes.Diamond(o.Tile, 1, HouseWallHeight);
        var apex = new Point2(eaves[0].X, ((eaves[0].Y + eaves[2].Y) / 2) - HouseRoofHeight);
        o.Body.Polygon("roof", [eaves[0], eaves[1], apex], Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("roof", [eaves[3], eaves[0], apex], Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("roof", [eaves[3], eaves[2], apex], Fill.Solid, Palette.Shade(color, 80), Palette.Edge);
        o.Body.Polygon("roof", [eaves[2], eaves[1], apex], Fill.Solid, Palette.Shade(color, 65), Palette.Edge);
        o.Overlay.Label(label, apex.X, apex.Y - 4, color, Palette.LabelText);
        if (stale)
        {
            StaleMark(o, HouseWallHeight, new Point2(apex.X, eaves[2].Y - 10));
        }

        return o;
    }

    /// <summary>A house for an agent file the model could not read: dashed, with "?" and the label "unreadable" (research R8).</summary>
    private static IEnumerable<MapObject> UnreadableHouses(IReadOnlyList<string> files, int firstIndex)
    {
        for (var i = 0; i < files.Count; i++)
        {
            var o = new MapObject("house:unreadable:" + files[i], "house", Layout.HouseTile(firstIndex + i), 1);
            var gray = new BoxColors(Palette.Blueprint, Palette.Blueprint, Palette.Blueprint, Palette.Blueprint);
            o.Body.Walls("wall", o.Tile, 1, 0, HouseWallHeight, gray, Fill.Outline, dashed: true);
            o.Body.Top("wall", o.Tile, 1, HouseWallHeight, gray, Fill.Outline, dashed: true);
            var top = Shapes.Diamond(o.Tile, 1, HouseWallHeight);
            var (width, _) = BitmapFont.Measure("?", 2);
            o.Body.Text("unreadable_mark", "?", new Point2(top[0].X - (width / 2), top[0].Y + 4), 2, Palette.Blueprint);
            o.Overlay.Label("unreadable", top[0].X, top[0].Y - 4, Palette.Blueprint, Palette.LabelText);
            yield return o;
        }
    }
}
