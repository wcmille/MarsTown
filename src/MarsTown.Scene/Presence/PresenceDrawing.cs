using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Agents with presence rows (feature 005): one placeholder figure per row, placed and posed by its animation's
/// <see cref="AnimationLook"/>. A walking figure is placed on the straight line between its two ends by the time
/// (research R9).
/// </summary>
internal static class PresenceDrawing
{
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
            .Where(x => x.Row.AnimationLook.Sleeps)
            .OrderBy(x => x.Row.WorktreePath is not null)
            .ThenBy(x => x.Row.WorktreePath, StringComparer.Ordinal)
            .Select(x => (int?)x.Index)
            .FirstOrDefault();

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
        var animation = row.AnimationLook;
        if (Spot(animation, at, row) is not { } s)
        {
            return null;
        }

        var o = new MapObject(at.Frame, id, "agent", s.Tile, s.Size, rank: 1) { Front = s.Feet.Y };
        animation.Draw(new FigurePose(o, s.Feet, look.Color, look.Name, Frame(at.Now, row.Walk), () => WalkDirection(at, row)));
        return new Figure(o, s.Feet);
    }

    /// <summary>A sleeper lies inside its house when it is the one drawn there, a walker is on its way, any other figure stands at its place.</summary>
    private static AgentSpot? Spot(AnimationLook animation, Ends at, PresenceView row) => animation switch
    {
        { Sleeps: true } => at.SleepsInside ? Inside(at) : null,
        { Walks: true } => WalkSpot(at, row),
        _ => At(at, row.Place, row.File),
    };

    /// <summary>
    /// The frame of the walk cycle: from the time since the walk began, the first before it, after its end and when a
    /// time is missing.
    /// </summary>
    private static int Frame(DateTimeOffset? at, WalkView? walk) =>
        at is { } now && walk is not null && WalkTimes.Of(walk) is (DateTimeOffset start, DateTimeOffset end) && now > start && now < end
            ? (int)((long)(now - start).TotalMilliseconds / FrameMilliseconds % WalkFrames)
            : 0;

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
        view.Agents.SelectMany(a => a.Presence).Concat(view.Anonymous).Any(r => r.AnimationLook.Walks && r.Walk is { } walk && WalkTimes.Of(walk).End is { } end && end > time);

    /// <summary>How far along the walk the draw time is, 0 to 1; 0 when a time is missing or unreadable.</summary>
    private static double Fraction(DateTimeOffset? at, WalkView walk)
    {
        if (at is not { } now || WalkTimes.Of(walk) is not (DateTimeOffset start, DateTimeOffset end) || end <= start)
        {
            return 0;
        }

        return Math.Clamp((now - start) / (end - start), 0, 1);
    }

    private static bool Time(string? text, out DateTimeOffset time) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out time);
}
