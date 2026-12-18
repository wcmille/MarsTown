using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Agents with presence rows (feature 005): one placeholder figure per row, drawn by its animation name from 005's
/// animation table. Each placeholder differs by shape and by a text tag, never by color alone (research R7). A
/// walking figure is placed on the straight line between its two ends by the time (research R9).
/// </summary>
internal static class PresenceDrawing
{
    internal const string SleepingTag = "zZZ";
    internal const string WalkingTag = ">>";
    internal const string WeldingTag = "*";
    internal const string WaitingTag = "?";

    private const int FootprintStep = 6;

    /// <summary>The buildings an agent is inside according to its presence rows (FR-003, 005 <c>inside_building</c>).</summary>
    internal static IEnumerable<int> Occupied(ColonyView view, Dictionary<string, int> features) =>
        view.Agents
            .SelectMany(a => a.Presence)
            .Where(row => row.InsideBuilding)
            .Select(row => MapPlaces.BuildingOf(row.Place, features))
            .OfType<int>();

    /// <summary>The indexes (in <paramref name="housed"/>) of the houses with a sleeper inside (FR-018).</summary>
    internal static IReadOnlySet<int> Sleepers(List<AgentView> housed, IReadOnlySet<string> unreadable) =>
        Enumerable.Range(0, housed.Count).Where(i => !unreadable.Contains(housed[i].House!) && DrawnSleeper(housed[i]) is not null).ToHashSet();

    /// <summary>
    /// The one sleeping row of <paramref name="agent"/> drawn in its house: the first in ordinal worktree-path order, a
    /// row with no path first (005 FR-020, one figure per house); null when no row sleeps.
    /// </summary>
    internal static int? DrawnSleeper(AgentView agent) =>
        agent.Presence
            .Select((row, index) => (Row: row, Index: index))
            .Where(x => x.Row.Animation == SleepingAnimation)
            .OrderBy(x => x.Row.WorktreePath is not null)
            .ThenBy(x => x.Row.WorktreePath, StringComparer.Ordinal)
            .Select(x => (int?)x.Index)
            .FirstOrDefault();

    private const string SleepingAnimation = "sleeping";

    internal static IEnumerable<MapObject> Figures(ColonyView view, MapFrame frame, List<AgentView> housed, Dictionary<string, int> features, IReadOnlySet<string> unreadable)
    {
        var farmSlots = FarmSlots(view);
        for (var agentIndex = 0; agentIndex < view.Agents.Count; agentIndex++)
        {
            var agent = view.Agents[agentIndex];
            if (MapPlaces.NoHouse.Contains(agent.Name))
            {
                continue;
            }

            var houseIndex = housed.FindIndex(h => ReferenceEquals(h, agent));
            var sleeper = houseIndex >= 0 && !unreadable.Contains(agent.House!) ? DrawnSleeper(agent) : null;
            for (var row = 0; row < agent.Presence.Count; row++)
            {
                var id = "agent:" + agent.Name.ToLowerInvariant() + (agent.Presence.Count > 1 ? ":" + row.ToString(CultureInfo.InvariantCulture) : "");
                var at = new Ends(view, frame, houseIndex, features, farmSlots.GetValueOrDefault((agentIndex, row)), sleeper == row);
                var figure = PresenceFigure(at, agent, agentIndex, agent.Presence[row], id);
                if (figure is not null)
                {
                    if (agent.Presence.Count > 1 && !at.SleepsInside && agent.Presence[row].Label is string label)
                    {
                        figure.Object.Overlay.Label(label, figure.Feet.X, figure.Feet.Y + 14, Palette.Agent(agent.Name, agentIndex), Palette.LabelText);
                    }

                    yield return figure.Object;
                }
            }
        }
    }

    private sealed record Figure(MapObject Object, Point2 Feet);

    /// <summary>
    /// What a figure's spots depend on: the view, its house, the buildings, its farm tile (014 R13) and whether it is
    /// the sleeper drawn inside its house (005 US7).
    /// </summary>
    private sealed record Ends(ColonyView View, MapFrame Frame, int HouseIndex, Dictionary<string, int> Features, int FarmSlot, bool SleepsInside);

    /// <summary>
    /// The farm tile of each row at the farm, working there or walking to or from it (014 research R13): rows in ordinal
    /// order of worktree path, a row with no path first, then by agent; the k-th row takes <see cref="Layout.FarmFigureTile"/> k.
    /// </summary>
    private static Dictionary<(int Agent, int Row), int> FarmSlots(ColonyView view) =>
        view.Agents
            .SelectMany((a, i) => a.Presence.Select((row, r) => (Key: (i, r), Row: row, a.Name)))
            .Where(x => IsAtFarm(x.Row))
            .OrderBy(x => x.Row.WorktreePath is not null)
            .ThenBy(x => x.Row.WorktreePath, StringComparer.Ordinal)
            .ThenBy(x => x.Name, StringComparer.Ordinal)
            .Select((x, k) => (x.Key, k))
            .ToDictionary(x => x.Key, x => x.k);

    private static bool IsAtFarm(PresenceView row) =>
        row.Animation != "sleeping" && (row.Place == FarmPlace || row.Walk?.From == FarmPlace || row.Walk?.To == FarmPlace);

    private const string FarmPlace = "farm";

    private static Figure? PresenceFigure(Ends at, AgentView agent, int agentIndex, PresenceView row, string id)
    {
        var house = at.HouseIndex >= 0 ? MapPlaces.HouseSpot(at.HouseIndex) : ((Tile, Point2)?)null;
        (Tile Tile, Point2 Feet, int Size)? spot = row.Animation switch
        {
            SleepingAnimation => at.SleepsInside ? (MapPlaces.HouseInside(at.HouseIndex).Tile, MapPlaces.HouseInside(at.HouseIndex).Feet, 1) : null,
            "walking" => WalkSpot(at, row),
            _ => PlaceEnd(at, row, row.Place) is { } place ? (place.Tile, place.Feet, place.Size)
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
            case SleepingAnimation:
                Sleeping(o, s.Feet, color, agent.Name);
                break;
            case "walking":
                AgentDrawing.Standing(o, s.Feet, color, agent.Name);
                Footprints(o, s.Feet, WalkDirection(at, row));
                Tag(o, WalkingTag, s.Feet);
                break;
            case "standing_with_question_mark":
                o.Body.Polygon("wait_ring", Shapes.Ellipse(s.Feet, 11, 4), Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
                AgentDrawing.Standing(o, s.Feet, color, agent.Name);
                var (width, height) = BitmapFont.Measure(WaitingTag, 1);
                o.Body.Polygon("bubble", Shapes.Rect(s.Feet.X - (width / 2) - 3, s.Feet.Y - 40, width + 6, height + 6), Fill.Solid, Palette.LabelBox, Palette.LabelText);
                Tag(o, WaitingTag, s.Feet);
                break;
            default:
                AgentDrawing.Standing(o, s.Feet, color, agent.Name);
                o.Body.Polygon("spark", Spark(s.Feet.X + 9, s.Feet.Y - 10), Fill.Solid, Palette.InProgress, Palette.InProgress);
                o.Body.Polygon("spark", Spark(s.Feet.X + 13, s.Feet.Y - 14), Fill.Solid, Palette.InProgress, Palette.InProgress);
                Tag(o, WeldingTag, s.Feet);
                break;
        }

        return new Figure(o, s.Feet);
    }

    /// <summary>Lying on the floor inside the house, with zZZ above the opening (005 FR-017).</summary>
    private static void Sleeping(MapObject o, Point2 feet, Rgba color, string name)
    {
        var eavesTop = Shapes.Diamond(o.Tile, 1, AgentDrawing.HouseWallHeight)[0];
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet with { Y = feet.Y - 1 }, 12, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        o.Body.Polygon("agent_lying", Shapes.Rect(feet.X - 8, feet.Y - 7, 16, 6), Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X + 12, feet.Y - 4), 4, 4), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Text("agent_initial", name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 7), 1, Palette.Visor);
        var (width, _) = BitmapFont.Measure(SleepingTag, 1);
        o.Overlay.Text("state_tag", SleepingTag, new Point2(eavesTop.X - (width / 2), eavesTop.Y - 30), 1, Palette.LabelText);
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
    private static (Tile, Point2, int)? WalkSpot(Ends at, PresenceView row)
    {
        var ends = WalkEnds(at, row);
        if (ends is not { } e)
        {
            return null;
        }

        var f = row.Walk is { } walk ? Fraction(at.View.PresenceAt, walk) : 0;
        var feet = new Point2(
            e.From.Feet.X + (int)Math.Round((e.To.Feet.X - e.From.Feet.X) * f, MidpointRounding.AwayFromZero),
            e.From.Feet.Y + (int)Math.Round((e.To.Feet.Y - e.From.Feet.Y) * f, MidpointRounding.AwayFromZero));
        var deeper = Depth(e.From) >= Depth(e.To) ? e.From : e.To;
        return (deeper.Tile, feet, deeper.Size);
    }

    private static (double X, double Y) WalkDirection(Ends at, PresenceView row)
    {
        if (WalkEnds(at, row) is not { } e)
        {
            return (1, 0);
        }

        double dx = e.To.Feet.X - e.From.Feet.X, dy = e.To.Feet.Y - e.From.Feet.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        return length < 1 ? (1, 0) : (dx / length, dy / length);
    }

    private sealed record End(Tile Tile, Point2 Feet, int Size);

    private static int Depth(End end) => end.Tile.X + end.Tile.Y + end.Size;

    /// <summary>The two ends of a walk: a place with a spot (<see cref="PlaceEnd"/>) or the agent's house; an unknown end is the house.</summary>
    private static (End From, End To)? WalkEnds(Ends at, PresenceView row)
    {
        End? house = at.HouseIndex >= 0 ? new End(MapPlaces.HouseSpot(at.HouseIndex).Tile, MapPlaces.HouseSpot(at.HouseIndex).Feet, 1) : null;
        End? At(string? place) => PlaceEnd(at, row, place) ?? house;
        return At(row.Walk?.From) is { } from && At(row.Walk?.To ?? row.Place) is { } to ? (from, to) : null;
    }

    /// <summary>
    /// Where a figure stands at <paramref name="place"/>: a drawn feature's building, the row's alien site, a drawn office
    /// (014) or the row's farm tile (014); null for any other place.
    /// </summary>
    private static End? PlaceEnd(Ends at, PresenceView row, string? place)
    {
        if (MapPlaces.BuildingOf(place, at.Features) is int b)
        {
            return new End(at.Frame.BuildingTile(b), MapPlaces.BuildingSpot(at.Frame, b), Layout.BuildingSize);
        }

        if (WorkplaceDrawing.Spot(at.View, place) is { } office)
        {
            return new End(office.Tile, office.Feet, Layout.WorkplaceSize);
        }

        if (place == ColonyCenterDrawing.Place)
        {
            return new End(Layout.ColonyCenterTile, ColonyCenterDrawing.Spot, Layout.ColonyCenterSize);
        }

        if (place == FarmPlace)
        {
            var tile = Layout.FarmFigureTile(at.FarmSlot, at.Frame.FarmDepth(at.View.Features.Count));
            var top = Layout.Project(tile.X, tile.Y);
            return new End(tile, top with { Y = top.Y + (Layout.TileHeight / 2) }, 1);
        }

        return SiteEnd(at.View, at.Frame, row, place);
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

    /// <summary>
    /// The standing spot for <paramref name="place"/> when it is the alien attack site and a drawn site has the row's
    /// worktree (ignoring case, FR-021); null otherwise, so the figure stays at its house.
    /// </summary>
    private static End? SiteEnd(ColonyView view, MapFrame frame, PresenceView row, string? place)
    {
        if (place != AlienDrawing.AttackSite || row.WorktreePath is null)
        {
            return null;
        }

        var site = view.Alien?.Sites.FirstOrDefault(s => string.Equals(s.Worktree, row.WorktreePath, StringComparison.OrdinalIgnoreCase));
        return site is null ? null : new End(frame.AlienSiteTile(site.Index), AlienDrawing.FloydSpot(frame, site.Index), Layout.AlienSiteSize);
    }
}
