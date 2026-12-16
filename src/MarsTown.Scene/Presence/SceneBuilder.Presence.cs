using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Agents with presence rows (feature 005): one placeholder figure per row, drawn by its animation name from 005's
/// animation table. Each placeholder differs by shape and by a text tag, never by color alone (research R7). A
/// walking figure is placed on the straight line between its two ends by the time (research R9).
/// </summary>
public static partial class SceneBuilder
{
    public const string SleepingTag = "zZZ";
    public const string WalkingTag = ">>";
    public const string WeldingTag = "*";
    public const string WaitingTag = "?";

    private const string Site = "construction-site:";
    private const int FootprintStep = 6;

    /// <summary>The buildings an agent is inside according to its presence rows (FR-003, 005 <c>inside_building</c>).</summary>
    private static IEnumerable<int> PresenceOccupied(ColonyView view, Dictionary<string, int> features) =>
        view.Agents
            .SelectMany(a => a.Presence)
            .Where(row => row.InsideBuilding)
            .Select(row => BuildingOf(row.Place, features))
            .OfType<int>();

    private static IEnumerable<MapObject> PresenceFigures(ColonyView view, List<AgentView> housed, Dictionary<string, int> features)
    {
        for (var agentIndex = 0; agentIndex < view.Agents.Count; agentIndex++)
        {
            var agent = view.Agents[agentIndex];
            if (NoHouse.Contains(agent.Name))
            {
                continue;
            }

            var houseIndex = housed.FindIndex(h => ReferenceEquals(h, agent));
            for (var row = 0; row < agent.Presence.Count; row++)
            {
                var id = "agent:" + agent.Name.ToLowerInvariant() + (agent.Presence.Count > 1 ? ":" + row.ToString(CultureInfo.InvariantCulture) : "");
                var figure = PresenceFigure(view, agent, agentIndex, agent.Presence[row], id, houseIndex, features);
                if (figure is not null)
                {
                    if (agent.Presence.Count > 1 && agent.Presence[row].Label is string label)
                    {
                        figure.Object.Overlay.Label(label, figure.Feet.X, figure.Feet.Y + 14, Palette.Agent(agent.Name, agentIndex), Palette.LabelText);
                    }

                    yield return figure.Object;
                }
            }
        }
    }

    private sealed record Figure(MapObject Object, Point2 Feet);

    private static Figure? PresenceFigure(
        ColonyView view, AgentView agent, int agentIndex, PresenceView row, string id, int houseIndex, Dictionary<string, int> features)
    {
        var house = houseIndex >= 0 ? HouseSpot(houseIndex) : ((Tile, Point2)?)null;
        (Tile Tile, Point2 Feet, int Size)? spot = row.Animation switch
        {
            "sleeping" => house is { } h ? (h.Item1, h.Item2, 1) : null,
            "walking" => WalkSpot(view, row, houseIndex, features),
            _ => BuildingOf(row.Place, features) is int b ? (Layout.BuildingTile(b), BuildingSpot(b), Layout.BuildingSize)
                : SiteEnd(view, row, row.Place) is { } site ? (site.Tile, site.Feet, site.Size)
                : house is { } h2 ? (h2.Item1, h2.Item2, 1) : null,
        };
        if (spot is not { } s)
        {
            return null;
        }

        var o = new MapObject(id, "agent", s.Tile, s.Size, rank: 1);
        var color = Palette.Agent(agent.Name, agentIndex);
        switch (row.Animation)
        {
            case "sleeping":
                Sleeping(o, s.Feet, color, agent.Name);
                break;
            case "walking":
                Standing(o, s.Feet, color, agent.Name);
                Footprints(o, s.Feet, WalkDirection(view, row, houseIndex, features));
                Tag(o, WalkingTag, s.Feet);
                break;
            case "standing_with_question_mark":
                o.Body.Polygon("wait_ring", Shapes.Ellipse(s.Feet, 11, 4), Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
                Standing(o, s.Feet, color, agent.Name);
                var (width, height) = BitmapFont.Measure(WaitingTag, 1);
                o.Body.Polygon("bubble", Shapes.Rect(s.Feet.X - (width / 2) - 3, s.Feet.Y - 40, width + 6, height + 6), Fill.Solid, Palette.LabelBox, Palette.LabelText);
                Tag(o, WaitingTag, s.Feet);
                break;
            default:
                Standing(o, s.Feet, color, agent.Name);
                o.Body.Polygon("spark", Spark(s.Feet.X + 9, s.Feet.Y - 10), Fill.Solid, Palette.InProgress, Palette.InProgress);
                o.Body.Polygon("spark", Spark(s.Feet.X + 13, s.Feet.Y - 14), Fill.Solid, Palette.InProgress, Palette.InProgress);
                Tag(o, WeldingTag, s.Feet);
                break;
        }

        return new Figure(o, s.Feet);
    }

    /// <summary>A standing placeholder figure whose feet are at <paramref name="feet"/> (as 004 draws agents).</summary>
    private static void Standing(MapObject o, Point2 feet, Rgba color, string name)
    {
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet, 8, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        o.Body.Polygon("agent", Shapes.Rect(feet.X - 6, feet.Y - 15, 12, 13), Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X, feet.Y - 20), 6, 6), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Polygon("agent_visor", Shapes.Ellipse(new Point2(feet.X + 1, feet.Y - 20), 4, 3), Fill.Solid, Palette.Visor, Palette.Visor);
        o.Body.Text("agent_initial", name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 12), 1, Palette.Visor);
    }

    /// <summary>Lying in front of the house, with zZZ above the roof.</summary>
    private static void Sleeping(MapObject o, Point2 feet, Rgba color, string name)
    {
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet with { Y = feet.Y - 1 }, 12, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        o.Body.Polygon("agent_lying", Shapes.Rect(feet.X - 8, feet.Y - 7, 16, 6), Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X + 12, feet.Y - 4), 4, 4), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Text("agent_initial", name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 7), 1, Palette.Visor);
        var (width, _) = BitmapFont.Measure(SleepingTag, 1);
        o.Overlay.Text("state_tag", SleepingTag, new Point2(feet.X - (width / 2), feet.Y - 70), 1, Palette.LabelText);
    }

    /// <summary>The state's text tag above the figure's head.</summary>
    private static void Tag(MapObject o, string tag, Point2 feet)
    {
        var (width, _) = BitmapFont.Measure(tag, 1);
        o.Body.Text("state_tag", tag, new Point2(feet.X - (width / 2), feet.Y - 37), 1, Palette.LabelText);
    }

    /// <summary>Three footprints behind a walking figure, against its direction of travel.</summary>
    private static void Footprints(MapObject o, Point2 feet, (double X, double Y) direction)
    {
        for (var k = 1; k <= 3; k++)
        {
            var x = feet.X - (int)Math.Round(direction.X * FootprintStep * (k + 1), MidpointRounding.AwayFromZero);
            var y = feet.Y - (int)Math.Round(direction.Y * FootprintStep * (k + 1), MidpointRounding.AwayFromZero);
            o.Body.Polygon("footprint", [new(x - 2, y), new(x, y - 1), new(x + 2, y), new(x, y + 1)], Fill.Solid, Palette.Edge, Palette.Edge);
        }
    }

    private static Point2[] Spark(int x, int y) => [new(x, y - 3), new(x + 2, y), new(x, y + 3), new(x - 2, y)];

    /// <summary>
    /// The walking figure's spot: from its start toward its end by the time. It takes the depth of the deeper end, so
    /// it is drawn over both the building and the house it walks between.
    /// </summary>
    private static (Tile, Point2, int)? WalkSpot(ColonyView view, PresenceView row, int houseIndex, Dictionary<string, int> features)
    {
        var ends = WalkEnds(view, row, houseIndex, features);
        if (ends is not { } e)
        {
            return null;
        }

        var f = row.Walk is { } walk ? Fraction(view.PresenceAt, walk) : 0;
        var feet = new Point2(
            e.From.Feet.X + (int)Math.Round((e.To.Feet.X - e.From.Feet.X) * f, MidpointRounding.AwayFromZero),
            e.From.Feet.Y + (int)Math.Round((e.To.Feet.Y - e.From.Feet.Y) * f, MidpointRounding.AwayFromZero));
        var deeper = Depth(e.From) >= Depth(e.To) ? e.From : e.To;
        return (deeper.Tile, feet, deeper.Size);
    }

    private static (double X, double Y) WalkDirection(ColonyView view, PresenceView row, int houseIndex, Dictionary<string, int> features)
    {
        if (WalkEnds(view, row, houseIndex, features) is not { } e)
        {
            return (1, 0);
        }

        double dx = e.To.Feet.X - e.From.Feet.X, dy = e.To.Feet.Y - e.From.Feet.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        return length < 1 ? (1, 0) : (dx / length, dy / length);
    }

    private sealed record End(Tile Tile, Point2 Feet, int Size);

    private static int Depth(End end) => end.Tile.X + end.Tile.Y + end.Size;

    /// <summary>The two ends of a walk: a construction site of a drawn feature or the agent's house; an unknown end is the house.</summary>
    private static (End From, End To)? WalkEnds(ColonyView view, PresenceView row, int houseIndex, Dictionary<string, int> features)
    {
        End? house = houseIndex >= 0 ? new End(HouseSpot(houseIndex).Tile, HouseSpot(houseIndex).Feet, 1) : null;
        End? At(string? place) => BuildingOf(place, features) is int b ? new End(Layout.BuildingTile(b), BuildingSpot(b), Layout.BuildingSize) : SiteEnd(view, row, place) ?? house;
        return At(row.Walk?.From) is { } from && At(row.Walk?.To ?? row.Place) is { } to ? (from, to) : null;
    }

    /// <summary>How far along the walk the presence time is, 0 to 1; 0 when the time is missing or unreadable.</summary>
    private static double Fraction(string? at, WalkView walk)
    {
        if (!Time(at, out var now) || !Time(walk.StartedAt, out var start) || !Time(walk.EndsAt, out var end) || end <= start)
        {
            return 0;
        }

        return Math.Clamp((now - start) / (end - start), 0, 1);
    }

    private static bool Time(string? text, out DateTimeOffset time) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out time);

    private static int? BuildingOf(string? place, Dictionary<string, int> features) =>
        place is not null && place.StartsWith(Site, StringComparison.Ordinal) && features.TryGetValue(place[Site.Length..], out var index) ? index : null;

    private static Point2 BuildingSpot(int index)
    {
        var tile = Layout.BuildingTile(index);
        return Layout.Project(tile.X + 1, tile.Y + 1);
    }

    private static (Tile Tile, Point2 Feet) HouseSpot(int houseIndex)
    {
        var house = Layout.HouseTile(houseIndex);
        var tile = new Tile(house.X, house.Y + 1);
        var top = Layout.Project(tile.X, tile.Y);
        return (tile, top with { Y = top.Y + (Layout.TileHeight / 2) });
    }

    /// <summary>The index of each feature by id, as the map lays the buildings out.</summary>
    private static Dictionary<string, int> FeatureIndex(ColonyView view)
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

    /// <summary>
    /// The standing spot for <paramref name="place"/> when it is the alien attack site and a drawn site has the row's
    /// worktree (ignoring case, FR-021); null otherwise, so the figure stays at its house.
    /// </summary>
    private static End? SiteEnd(ColonyView view, PresenceView row, string? place)
    {
        if (place != AlienDrawing.AttackSite || row.WorktreePath is null)
        {
            return null;
        }

        var site = view.Alien?.Sites.FirstOrDefault(s => string.Equals(s.Worktree, row.WorktreePath, StringComparison.OrdinalIgnoreCase));
        return site is null ? null : new End(Layout.AlienSiteTile(site.Index), AlienDrawing.FloydSpot(site.Index), Layout.AlienSiteSize);
    }
}
