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

    /// <summary>The agent placeholder figure, inside the building it works at or in front of its house, at its spot.</summary>
    internal static MapObject AgentFigure(MapFrame frame, AgentView agent, int agentIndex, AgentSpot spot)
    {
        var o = new MapObject(frame, "agent:" + agent.Name.ToLowerInvariant(), "agent", spot.Tile, spot.Size, rank: 1) { Front = spot.Feet.Y };
        Standing(o, spot.Feet, Palette.Agent(agent.Name, agentIndex), agent.Name);
        return o;
    }

    /// <summary>
    /// A standing placeholder figure whose feet are at <paramref name="feet"/>; <paramref name="lift"/> raises the figure
    /// over its shadow, as a walking one is at some of its frames.
    /// </summary>
    /// <remarks>With no <paramref name="name"/> (an anonymous agent, 017 FR-007) the chest carries a white chevron in place of the initial letter.</remarks>
    internal static void Standing(MapObject o, Point2 feet, Rgba color, string? name, int lift = 0)
    {
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet, 8, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        feet = feet with { Y = feet.Y - lift };
        o.Body.Polygon("agent", Shapes.Rect(feet.X - 6, feet.Y - 15, 12, 13), Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X, feet.Y - 20), 6, 6), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Polygon("agent_visor", Shapes.Ellipse(new Point2(feet.X + 1, feet.Y - 20), 4, 3), Fill.Solid, Palette.Visor, Palette.Visor);
        if (name is null)
        {
            // The two strokes of the chevron (docs/mockups/2026-12-22/Anonymous.html), each a 2-pixel band.
            o.Body.Polygon(AnonymousMark, [new(feet.X - 5, feet.Y - 5), new(feet.X, feet.Y - 10), new(feet.X, feet.Y - 8), new(feet.X - 4, feet.Y - 4)], Fill.Solid, Palette.LabelText, Palette.LabelText);
            o.Body.Polygon(AnonymousMark, [new(feet.X, feet.Y - 10), new(feet.X + 5, feet.Y - 5), new(feet.X + 4, feet.Y - 4), new(feet.X, feet.Y - 8)], Fill.Solid, Palette.LabelText, Palette.LabelText);
            return;
        }

        o.Body.Text("agent_initial", name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 12), 1, Palette.Visor);
    }

    /// <summary>The part of an anonymous agent's chevron (017 FR-007).</summary>
    internal const string AnonymousMark = "anonymous_mark";

    internal static IEnumerable<MapObject> Houses(MapFrame frame, List<AgentView> withHouse, bool stale, IReadOnlySet<string> unreadable, IReadOnlySet<int> sleepers)
    {
        var labels = Layout.UniqueLabels(withHouse.Select(a => a.Name).ToList());
        for (var i = 0; i < withHouse.Count; i++)
        {
            yield return unreadable.Contains(withHouse[i].House!)
                ? UnreadableHouse(frame, withHouse[i].House!, i)
                : House(frame, withHouse[i], labels[i], i, stale, sleepers.Contains(i));
        }
    }

    private static MapObject House(MapFrame frame, AgentView agent, string label, int index, bool stale, bool open)
    {
        var o = new MapObject(frame, agent.House!, "house", Layout.HouseTile(index), 1);
        var color = Palette.Agent(agent.Name, index);
        var low = o.Ground;
        var eaves = frame.Diamond(o.Tile, 1, HouseWallHeight);
        var middle = new Point2((eaves[0].X + eaves[2].X) / 2, (eaves[0].Y + eaves[2].Y) / 2);
        var apex = middle with { Y = middle.Y - HouseRoofHeight };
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
            o.Body.Walls("wall", low, 0, HouseWallHeight, walls, Fill.Solid);
            if (low[2].X - low[3].X > 1)
            {
                // The door is on one wall and turns with the house; it shows while that wall faces the viewer.
                var doorBottom = new Point2((low[3].X + (2 * low[2].X)) / 3, (low[3].Y + (2 * low[2].Y)) / 3);
                var doorStart = new Point2((low[3].X + low[2].X) / 2, (low[3].Y + low[2].Y) / 2);
                o.Body.Polygon("door", [doorStart, doorBottom, doorBottom with { Y = doorBottom.Y - 12 }, doorStart with { Y = doorStart.Y - 12 }], Fill.Solid, Palette.Door, Palette.Door);
            }

            Roof(o, eaves, apex, color);
        }

        o.Overlay.Label(label, apex.X, apex.Y - 4, color, Palette.LabelText);
        if (stale)
        {
            o.StaleMark(HouseWallHeight, new Point2(apex.X, MapFrame.Base(eaves).Y - 10));
        }

        return o;
    }

    /// <summary>The pyramid roof, its farther faces drawn first; the near faces are shaded, the right one darker.</summary>
    private static void Roof(MapObject o, Point2[] eaves, Point2 apex, Rgba color)
    {
        var middleY = eaves[0].Y + eaves[2].Y;
        var middleX = eaves[0].X + eaves[2].X;
        (Point2 A, Point2 B)[] faces = [(eaves[0], eaves[1]), (eaves[3], eaves[0]), (eaves[3], eaves[2]), (eaves[2], eaves[1])];
        foreach (var (a, b) in faces.OrderBy(f => f.A.Y + f.B.Y))
        {
            var shade = a.Y + b.Y < middleY - 2 ? color : Palette.Shade(color, a.X + b.X <= middleX + 2 ? 80 : 65);
            o.Body.Polygon("roof", [a, b, apex], Fill.Solid, shade, Palette.Edge);
        }
    }

    /// <summary>The house of an agent whose file has no name: dashed, with "?" and the label "unreadable" (research R8).</summary>
    private static MapObject UnreadableHouse(MapFrame frame, string house, int index)
    {
        var o = new MapObject(frame, house, "house", Layout.HouseTile(index), 1);
        var gray = new BoxColors(Palette.Blueprint, Palette.Blueprint, Palette.Blueprint, Palette.Blueprint);
        o.Body.Walls("wall", o.Ground, 0, HouseWallHeight, gray, Fill.Outline, dashed: true);
        o.Body.Top("wall", o.Ground, HouseWallHeight, gray, Fill.Outline, dashed: true);
        var top = MapFrame.Apex(frame.Diamond(o.Tile, 1, HouseWallHeight));
        var (width, _) = BitmapFont.Measure("?", 2);
        o.Body.Text("unreadable_mark", "?", new Point2(top.X - (width / 2), top.Y + 4), 2, Palette.Blueprint);
        o.Overlay.Label("unreadable", top.X, top.Y - 4, Palette.Blueprint, Palette.LabelText);
        return o;
    }
}
