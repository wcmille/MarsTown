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

    /// <summary>The frames of the walk cycle, as 005's animation table gives them, and the time each is shown.</summary>
    internal const int WalkFrames = 4;
    private const int FrameMilliseconds = 125;

    /// <summary>The buildings an agent is inside according to its presence rows (FR-003, 005 <c>inside_building</c>).</summary>
    internal static IEnumerable<int> Occupied(ColonyView view, Dictionary<string, int> features) =>
        view.Agents
            .SelectMany(a => a.Presence)
            .Concat(view.Anonymous)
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

    internal static IEnumerable<MapObject> Figures(ColonyView view, MapFrame frame, List<AgentView> housed, AgentSpots spots, IReadOnlySet<string> unreadable, DateTimeOffset? drawAt)
    {
        var now = drawAt ?? (Time(view.PresenceAt, out var read) ? read : null);
        var agents = AnonymousFigures.WithAnonymous(view);
        for (var agentIndex = 0; agentIndex < agents.Count; agentIndex++)
        {
            var agent = agents[agentIndex];
            var anonymous = AnonymousFigures.IsAnonymous(view, agentIndex);
            if (MapPlaces.NoHouse.Contains(agent.Name))
            {
                continue;
            }

            var houseIndex = housed.FindIndex(h => ReferenceEquals(h, agent));
            var sleeper = houseIndex >= 0 && !unreadable.Contains(agent.House!) ? DrawnSleeper(agent) : null;
            for (var row = 0; row < agent.Presence.Count; row++)
            {
                var id = anonymous
                    ? agent.Name
                    : "agent:" + agent.Name.ToLowerInvariant() + (agent.Presence.Count > 1 ? ":" + row.ToString(CultureInfo.InvariantCulture) : "");
                var at = new Ends(frame, spots, now, houseIndex, agentIndex, row, sleeper == row);
                var look = anonymous ? new Look(Palette.Anonymous, null) : new Look(Palette.Agent(agent.Name, agentIndex), agent.Name);
                var figure = PresenceFigure(at, look, agent.Presence[row], id);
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

    /// <summary>A figure's body color and the name whose initial it carries; no name for an anonymous agent (017), which carries its mark.</summary>
    private sealed record Look(Rgba Color, string? Name);

    /// <summary>What a figure's spot depends on, and whether it is the sleeper drawn inside its house (005 US7).</summary>
    private sealed record Ends(MapFrame Frame, AgentSpots Spots, DateTimeOffset? Now, int HouseIndex, int AgentIndex, int Row, bool SleepsInside);

    private static Figure? PresenceFigure(Ends at, Look look, PresenceView row, string id)
    {
        var spot = row.Animation switch
        {
            SleepingAnimation => at.SleepsInside ? Inside(at) : null,
            "walking" => WalkSpot(at, row),
            _ => At(at, row.Place, row.File),
        };
        if (spot is not { } s)
        {
            return null;
        }

        var o = new MapObject(at.Frame, id, "agent", s.Tile, s.Size, rank: 1) { Front = s.Feet.Y };
        var (color, name) = (look.Color, look.Name);
        switch (row.Animation)
        {
            case SleepingAnimation when name is not null:
                Sleeping(o, s.Feet, color, name);
                break;
            case "walking":
                Walker(o, s.Feet, color, name, Frame(at.Now, row.Walk));
                Footprints(o, s.Feet, WalkDirection(at, row));
                Tag(o, WalkingTag, s.Feet);
                break;
            case "standing_with_question_mark":
                o.Body.Polygon("wait_ring", Shapes.Ellipse(s.Feet, 11, 4), Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
                AgentDrawing.Standing(o, s.Feet, color, name);
                var (width, height) = BitmapFont.Measure(WaitingTag, 1);
                o.Body.Polygon("bubble", Shapes.Rect(s.Feet.X - (width / 2) - 3, s.Feet.Y - 40, width + 6, height + 6), Fill.Solid, Palette.LabelBox, Palette.LabelText);
                Tag(o, WaitingTag, s.Feet);
                break;
            default:
                AgentDrawing.Standing(o, s.Feet, color, name);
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
        var eavesTop = MapFrame.Apex(o.Frame.Diamond(o.Tile, 1, AgentDrawing.HouseWallHeight));
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet with { Y = feet.Y - 1 }, 12, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        o.Body.Polygon("agent_lying", Shapes.Rect(feet.X - 8, feet.Y - 7, 16, 6), Fill.Solid, color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X + 12, feet.Y - 4), 4, 4), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Text("agent_initial", name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 7), 1, Palette.Visor);
        var (width, _) = BitmapFont.Measure(SleepingTag, 1);
        o.Overlay.Text("state_tag", SleepingTag, new Point2(eavesTop.X - (width / 2), eavesTop.Y - 30), 1, Palette.LabelText);
    }

    /// <summary>
    /// The frame of the walk cycle: from the time since the walk began, the first before it, after its end and when a
    /// time is missing.
    /// </summary>
    private static int Frame(DateTimeOffset? at, WalkView? walk) =>
        at is { } now && walk is not null && Time(walk.StartedAt, out var start) && Time(walk.EndsAt, out var end) && now > start && now < end
            ? (int)((long)(now - start).TotalMilliseconds / FrameMilliseconds % WalkFrames)
            : 0;

    /// <summary>
    /// A walking figure in one of its 4 frames: the plain figure, a step on one foot with the body raised, both feet down,
    /// and a step on the other foot.
    /// </summary>
    private static void Walker(MapObject o, Point2 feet, Rgba color, string? name, int frame)
    {
        AgentDrawing.Standing(o, feet, color, name, lift: frame % 2);
        if (frame is 1 or 2)
        {
            Leg(o, feet.X - 5, feet.Y);
        }

        if (frame is 2 or 3)
        {
            Leg(o, feet.X + 2, feet.Y);
        }
    }

    private static void Leg(MapObject o, int x, int footY) =>
        o.Body.Polygon("agent_leg", Shapes.Rect(x, footY - 3, 3, 3), Fill.Solid, Palette.Edge, Palette.Edge);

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
    private static AgentSpot? WalkSpot(Ends at, PresenceView row)
    {
        var ends = WalkEnds(at, row);
        if (ends is not { } e)
        {
            return null;
        }

        var f = row.Walk is { } walk ? Fraction(at.Now, walk) : 0;
        var feet = new Point2(
            e.From.Feet.X + (int)Math.Round((e.To.Feet.X - e.From.Feet.X) * f, MidpointRounding.AwayFromZero),
            e.From.Feet.Y + (int)Math.Round((e.To.Feet.Y - e.From.Feet.Y) * f, MidpointRounding.AwayFromZero));
        var deeper = at.Frame.Depth(e.From.Tile, e.From.Size) >= at.Frame.Depth(e.To.Tile, e.To.Size) ? e.From : e.To;
        return deeper with { Feet = feet };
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

    private static AgentSpot Inside(Ends at)
    {
        var (tile, feet) = MapPlaces.HouseInside(at.Frame, at.HouseIndex);
        return new AgentSpot(tile, feet, 1);
    }

    /// <summary>Where a figure stands at <paramref name="place"/> (on the plot of <paramref name="file"/>), or in front of its house for a place not on the map.</summary>
    private static AgentSpot? At(Ends at, string? place, string? file = null) =>
        at.Spots.AtPlace(at.AgentIndex, at.Row, place, file) ?? at.Spots.AtHouse(at.AgentIndex, at.Row);

    /// <summary>The two ends of a walk; an unknown end is the agent's house.</summary>
    private static (AgentSpot From, AgentSpot To)? WalkEnds(Ends at, PresenceView row) =>
        At(at, row.Walk?.From, row.Walk?.FromFile) is { } from && At(at, row.Walk?.To ?? row.Place, row.Walk?.ToFile ?? row.File) is { } to ? (from, to) : null;

    /// <summary>True while a walking row of <paramref name="view"/> ends after <paramref name="time"/>.</summary>
    internal static bool WalksAfter(ColonyView view, DateTimeOffset time) =>
        view.Agents.SelectMany(a => a.Presence).Concat(view.Anonymous).Any(r => r.Animation == "walking" && r.Walk is { } walk && Time(walk.EndsAt, out var end) && end > time);

    /// <summary>How far along the walk the draw time is, 0 to 1; 0 when a time is missing or unreadable.</summary>
    private static double Fraction(DateTimeOffset? at, WalkView walk)
    {
        if (at is not { } now || !Time(walk.StartedAt, out var start) || !Time(walk.EndsAt, out var end) || end <= start)
        {
            return 0;
        }

        return Math.Clamp((now - start) / (end - start), 0, 1);
    }

    private static bool Time(string? text, out DateTimeOffset time) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out time);
}
