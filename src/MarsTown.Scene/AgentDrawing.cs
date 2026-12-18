namespace MarsTown.Scene;

/// <summary>Houses, unreadable houses and the figures of agents without presence rows.</summary>
internal static class AgentDrawing
{
    internal const int HouseWallHeight = 20;
    private const int HouseRoofHeight = 14;

    /// <summary>
    /// Where each drawn agent without presence rows is: the index of the feature whose construction site it is at, or
    /// null for at its house. Agents with no house that are not at a building are not drawn (colony-input.md rules).
    /// Agents with presence rows are drawn by <see cref="PresenceDrawing"/>.
    /// </summary>
    internal static List<(int AgentIndex, int? Building, int HouseIndex)> AgentPlaces(ColonyView view, List<AgentView> housed, Dictionary<string, int> features)
    {
        var places = new List<(int, int?, int)>();
        for (var agentIndex = 0; agentIndex < view.Agents.Count; agentIndex++)
        {
            var agent = view.Agents[agentIndex];
            if (MapPlaces.NoHouse.Contains(agent.Name) || agent.Presence.Count > 0)
            {
                continue;
            }

            var at = MapPlaces.BuildingOf(agent.Place, features);
            var houseIndex = housed.FindIndex(h => ReferenceEquals(h, agent));
            if (at is not null || houseIndex >= 0)
            {
                places.Add((agentIndex, at, houseIndex));
            }
        }

        return places;
    }

    /// <summary>The agent placeholder figure, inside the building it works at or in front of its house.</summary>
    internal static MapObject AgentFigure(MapFrame frame, AgentView agent, int agentIndex, int? buildingIndex, int houseIndex)
    {
        var id = "agent:" + agent.Name.ToLowerInvariant();
        MapObject o;
        Point2 feet;
        if (buildingIndex is int b)
        {
            o = new MapObject(id, "agent", frame.BuildingTile(b), Layout.BuildingSize, rank: 1);
            feet = MapPlaces.BuildingSpot(frame, b);
        }
        else
        {
            var house = MapPlaces.HouseSpot(houseIndex);
            o = new MapObject(id, "agent", house.Tile, 1, rank: 1);
            feet = house.Feet;
        }

        Standing(o, feet, Palette.Agent(agent.Name, agentIndex), agent.Name);
        return o;
    }

    /// <summary>A standing placeholder figure whose feet are at <paramref name="feet"/>.</summary>
    internal static void Standing(MapObject o, Point2 feet, Rgba color, string name)
    {
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet, 8, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        o.Body.Polygon("agent", Shapes.Rect(feet.X - 6, feet.Y - 15, 12, 13), Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X, feet.Y - 20), 6, 6), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Polygon("agent_visor", Shapes.Ellipse(new Point2(feet.X + 1, feet.Y - 20), 4, 3), Fill.Solid, Palette.Visor, Palette.Visor);
        o.Body.Text("agent_initial", name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 12), 1, Palette.Visor);
    }

    internal static IEnumerable<MapObject> Houses(List<AgentView> withHouse, bool stale, IReadOnlySet<string> unreadable, IReadOnlySet<int> sleepers)
    {
        var labels = Layout.UniqueLabels(withHouse.Select(a => a.Name).ToList());
        for (var i = 0; i < withHouse.Count; i++)
        {
            yield return unreadable.Contains(withHouse[i].House!)
                ? UnreadableHouse(withHouse[i].House!, i)
                : House(withHouse[i], labels[i], i, stale, sleepers.Contains(i));
        }
    }

    private static MapObject House(AgentView agent, string label, int index, bool stale, bool open)
    {
        var o = new MapObject(agent.House!, "house", Layout.HouseTile(index), 1);
        var color = Palette.Agent(agent.Name, index);
        var low = Shapes.Diamond(o.Tile, 1, 0);
        var eaves = Shapes.Diamond(o.Tile, 1, HouseWallHeight);
        var apex = new Point2(eaves[0].X, ((eaves[0].Y + eaves[2].Y) / 2) - HouseRoofHeight);
        if (open)
        {
            // Someone sleeps inside (005 FR-018, 012 FR-022): the floor on the ground, the back walls seen from inside and
            // the cut edge at the eaves; no front wall, door or roof.
            o.Body.Polygon("house_floor", low, Fill.Solid, Palette.Shade(color, 38), Palette.Edge);
            o.Body.BackWalls(low, HouseWallHeight);
            o.Body.Polygon("cutaway", eaves, Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
        }
        else
        {
            var walls = new BoxColors(Palette.Shade(color, 75), Palette.Shade(color, 60), Palette.Shade(color, 45), Palette.Edge);
            o.Body.Walls("wall", o.Tile, 1, 0, HouseWallHeight, walls, Fill.Solid);
            var doorBottom = new Point2((low[3].X + (2 * low[2].X)) / 3, (low[3].Y + (2 * low[2].Y)) / 3);
            var doorStart = new Point2((low[3].X + low[2].X) / 2, (low[3].Y + low[2].Y) / 2);
            o.Body.Polygon("door", [doorStart, doorBottom, doorBottom with { Y = doorBottom.Y - 12 }, doorStart with { Y = doorStart.Y - 12 }], Fill.Solid, Palette.Door, Palette.Door);
            o.Body.Polygon("roof", [eaves[0], eaves[1], apex], Fill.Solid, color, Palette.Edge);
            o.Body.Polygon("roof", [eaves[3], eaves[0], apex], Fill.Solid, color, Palette.Edge);
            o.Body.Polygon("roof", [eaves[3], eaves[2], apex], Fill.Solid, Palette.Shade(color, 80), Palette.Edge);
            o.Body.Polygon("roof", [eaves[2], eaves[1], apex], Fill.Solid, Palette.Shade(color, 65), Palette.Edge);
        }

        o.Overlay.Label(label, apex.X, apex.Y - 4, color, Palette.LabelText);
        if (stale)
        {
            o.StaleMark(HouseWallHeight, new Point2(apex.X, eaves[2].Y - 10));
        }

        return o;
    }

    /// <summary>The house of an agent whose file has no name: dashed, with "?" and the label "unreadable" (research R8).</summary>
    private static MapObject UnreadableHouse(string house, int index)
    {
        var o = new MapObject(house, "house", Layout.HouseTile(index), 1);
        var gray = new BoxColors(Palette.Blueprint, Palette.Blueprint, Palette.Blueprint, Palette.Blueprint);
        o.Body.Walls("wall", o.Tile, 1, 0, HouseWallHeight, gray, Fill.Outline, dashed: true);
        o.Body.Top("wall", o.Tile, 1, HouseWallHeight, gray, Fill.Outline, dashed: true);
        var top = Shapes.Diamond(o.Tile, 1, HouseWallHeight);
        var (width, _) = BitmapFont.Measure("?", 2);
        o.Body.Text("unreadable_mark", "?", new Point2(top[0].X - (width / 2), top[0].Y + 4), 2, Palette.Blueprint);
        o.Overlay.Label("unreadable", top[0].X, top[0].Y - 4, Palette.Blueprint, Palette.LabelText);
        return o;
    }
}
