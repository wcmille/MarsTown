namespace MarsTown.Scene;

/// <summary>Where one figure stands: the footprint that orders its drawing, and its feet on screen.</summary>
internal sealed record AgentSpot(Tile Tile, Point2 Feet, int Size);

/// <summary>
/// The spots of the agents outside the houses (005 US9, FR-025 to FR-027): the rows standing at one place share it,
/// ordered by worktree path (a row with no path first), then agent name. A walking row starts and ends on the spot it
/// has standing there with them, without moving them. Farm rows keep their own tiles (014 research R13) and sleepers lie
/// inside their houses. Anonymous agents (017) stand after the named ones at a place, and on the plot of their file.
/// </summary>
internal sealed class AgentSpots
{
    private const string FarmPlace = "farm";
    private const string SleepingAnimation = "sleeping";

    /// <summary>A place's lone spot, the footprint it lies on, and how far from its middle others may stand, in tiles.</summary>
    private sealed record Anchor(string Key, AgentSpot Lone, Tile Middle, int MiddleSize, double Reach);

    private sealed record Stand(int Agent, int Row, string? Path, string Name, Anchor Anchor, bool Walking = false, bool Anonymous = false);

    private readonly ColonyView view;
    private readonly List<AgentView> agents;
    private readonly FarmLayer? farm;
    private readonly MapFrame frame;
    private readonly List<AgentView> housed;
    private readonly Dictionary<string, int> features;
    private readonly Dictionary<(int Agent, int Row), int> farmSlots;
    private readonly Dictionary<(int Agent, int Row, string Key), (int K, int Count)> turns = [];
    private readonly Dictionary<int, AgentSpot> unreported = [];

    private AgentSpots(ColonyView view, MapFrame frame, List<AgentView> housed, Dictionary<string, int> features, FarmLayer? farm)
    {
        (this.view, this.frame, this.housed, this.features, this.farm) = (view, frame, housed, features, farm);
        agents = AnonymousFigures.WithAnonymous(view);
        farmSlots = FarmSlots(view, agents);
    }

    /// <summary>Gives every figure its turn at its place; <paramref name="places"/> are the agents without presence rows.</summary>
    internal static AgentSpots Of(ColonyView view, MapFrame frame, List<AgentView> housed, Dictionary<string, int> features, List<(int AgentIndex, int? Building, int HouseIndex)> places, FarmLayer? farm = null)
    {
        var spots = new AgentSpots(view, frame, housed, features, farm);
        var rows = spots.Rows().ToList();
        rows.AddRange(places.Select(p => new Stand(p.AgentIndex, -1, null, spots.agents[p.AgentIndex].Name,
            p.Building is int b ? spots.Building(b) : spots.House(p.HouseIndex)!)));
        var standing = rows.Where(s => !s.Walking).ToLookup(s => s.Anchor.Key);
        foreach (var at in standing)
        {
            var ordered = Ordered(at).ToList();
            for (var k = 0; k < ordered.Count; k++)
            {
                spots.turns[(ordered[k].Agent, ordered[k].Row, at.Key)] = (k, ordered.Count);
            }
        }

        foreach (var walker in rows.Where(s => s.Walking))
        {
            var ordered = Ordered(standing[walker.Anchor.Key].Append(walker)).ToList();
            spots.turns[(walker.Agent, walker.Row, walker.Anchor.Key)] = (ordered.IndexOf(walker), ordered.Count);
        }

        foreach (var s in rows.Where(s => s.Row < 0))
        {
            spots.unreported[s.Agent] = spots.Placed(s.Anchor, s.Agent, s.Row);
        }

        return spots;
    }

    private static IEnumerable<Stand> Ordered(IEnumerable<Stand> rows) =>
        rows.OrderBy(s => s.Anonymous).ThenBy(s => s.Path is not null).ThenBy(s => s.Path, StringComparer.Ordinal).ThenBy(s => s.Name, StringComparer.Ordinal).ThenBy(s => s.Row);

    /// <summary>The spot of an agent without presence rows.</summary>
    internal AgentSpot Unreported(int agentIndex) => unreported[agentIndex];

    /// <summary>The spot of a row at <paramref name="place"/> (on the plot of <paramref name="file"/> at the farm); null when the place is not on the map.</summary>
    internal AgentSpot? AtPlace(int agentIndex, int row, string? place, string? file = null) =>
        PlaceAnchor(agentIndex, row, place, file) is { } anchor ? Placed(anchor, agentIndex, row) : null;

    /// <summary>The spot of a row in front of its agent's house; null for an agent without one.</summary>
    internal AgentSpot? AtHouse(int agentIndex, int row) =>
        House(HouseIndex(agentIndex)) is { } anchor ? Placed(anchor, agentIndex, row) : null;

    internal int HouseIndex(int agentIndex) => housed.FindIndex(h => ReferenceEquals(h, agents[agentIndex]));

    private AgentSpot Placed(Anchor anchor, int agentIndex, int row)
    {
        var (k, count) = turns.GetValueOrDefault((agentIndex, row, anchor.Key), (0, 1));
        return anchor.Lone with { Feet = MapPlaces.Spread(frame, anchor.Middle, anchor.MiddleSize, anchor.Lone.Feet, anchor.Reach, k, count) };
    }

    /// <summary>Each presence row once at each place it stands at or walks between.</summary>
    private IEnumerable<Stand> Rows()
    {
        for (var a = 0; a < agents.Count; a++)
        {
            var agent = agents[a];
            if (MapPlaces.NoHouse.Contains(agent.Name))
            {
                continue;
            }

            for (var r = 0; r < agent.Presence.Count; r++)
            {
                var row = agent.Presence[r];
                if (row.Animation == SleepingAnimation)
                {
                    continue;
                }

                (string? Place, string? File)[] ends = row.Animation == "walking"
                    ? [(row.Walk?.From, row.Walk?.FromFile), (row.Walk?.To ?? row.Place, row.Walk?.ToFile ?? row.File)]
                    : [(row.Place, row.File)];
                var house = House(HouseIndex(a));
                foreach (var anchor in ends.Select(end => PlaceAnchor(a, r, end.Place, end.File) ?? house).OfType<Anchor>().DistinctBy(x => x.Key))
                {
                    yield return new Stand(a, r, row.WorktreePath, agent.Name, anchor, row.Animation == "walking", AnonymousFigures.IsAnonymous(view, a));
                }
            }
        }
    }

    private Anchor Building(int index)
    {
        var tile = frame.BuildingTile(index);
        return new Anchor("building:" + index, new(tile, MapPlaces.BuildingSpot(frame, index), Layout.BuildingSize), tile, Layout.BuildingSize, 0.625);
    }

    /// <summary>In front of a house the spots stay on its front tile.</summary>
    private Anchor? House(int houseIndex)
    {
        if (houseIndex < 0)
        {
            return null;
        }

        var (tile, feet) = MapPlaces.HouseSpot(frame, houseIndex);
        return new Anchor("house:" + houseIndex, new(tile, feet, 1), tile, 1, 0.45);
    }

    /// <summary>
    /// A drawn feature's building, a drawn office (014), the colony center, the row's farm tile (014) or its alien site;
    /// null for any other place.
    /// </summary>
    private Anchor? PlaceAnchor(int agentIndex, int row, string? place, string? file)
    {
        if (MapPlaces.BuildingOf(place, features) is int b)
        {
            return Building(b);
        }

        if (WorkplaceDrawing.Spot(view, frame, place) is { } office)
        {
            return new Anchor("office:" + place, new(office.Tile, office.Feet, Layout.WorkplaceSize), office.Tile, Layout.WorkplaceSize, 0.625);
        }

        if (place == ColonyCenterDrawing.Place)
        {
            var center = Layout.ColonyCenterTile;
            return new Anchor(place, new(center, ColonyCenterDrawing.Spot(frame), Layout.ColonyCenterSize), center, Layout.ColonyCenterSize, 0.625);
        }

        if (place == FarmPlace && PlotAnchor(file) is { } plot)
        {
            return plot;
        }

        if (place == FarmPlace)
        {
            var tile = frame.FarmFigureTile(farmSlots.GetValueOrDefault((agentIndex, row)), view.Features.Count);
            return new Anchor($"farm:{tile.X},{tile.Y}", new(tile, frame.Center(tile, 1), 1), tile, 1, 0.25);
        }

        return SiteAnchor(agents[agentIndex].Presence[row], place);
    }

    /// <summary>The middle of the farm plot of <paramref name="file"/> on the ground (017 FR-003); null when the farm has none.</summary>
    private Anchor? PlotAnchor(string? file)
    {
        if (farm is null || AnonymousPlot.Find(file, farm) is not { } plot || AnonymousPlot.Middle(plot, farm) is not { } middle)
        {
            return null;
        }

        var x = frame.FarmTile.X + (middle.U * frame.FarmWidth);
        var y = frame.FarmTile.Y + (middle.V * frame.FarmDepth(view.Features.Count));
        var tile = new Tile((int)Math.Floor(x), (int)Math.Floor(y));
        return new Anchor("plot:" + plot, new(tile, frame.Project(x, y), 1), tile, 1, 0.25);
    }

    /// <summary>
    /// The standing spot when <paramref name="place"/> is the alien attack site and a drawn site has the row's worktree
    /// (ignoring case, FR-021); null otherwise, so the figure stays at its house.
    /// </summary>
    private Anchor? SiteAnchor(PresenceView row, string? place)
    {
        if (place != AlienDrawing.AttackSite || row.WorktreePath is null)
        {
            return null;
        }

        var site = view.Alien?.Sites.FirstOrDefault(s => string.Equals(s.Worktree, row.WorktreePath, StringComparison.OrdinalIgnoreCase));
        if (site is null)
        {
            return null;
        }

        var tile = frame.AlienSiteTile(site.Index);
        return new Anchor("site:" + site.Index, new(tile, AlienDrawing.FloydSpot(frame, site.Index), Layout.AlienSiteSize), tile, Layout.AlienSiteSize, 0.25);
    }

    /// <summary>
    /// The farm tile of each row at the farm, working there or walking to or from it (014 research R13): rows in ordinal
    /// order of worktree path, a row with no path first, then by agent; the k-th row takes <see cref="Layout.FarmFigureTile"/> k.
    /// </summary>
    private static Dictionary<(int Agent, int Row), int> FarmSlots(ColonyView view, List<AgentView> agents) =>
        agents
            .SelectMany((a, i) => a.Presence.Select((row, r) => (Key: (i, r), Row: row, a.Name, Anonymous: AnonymousFigures.IsAnonymous(view, i))))
            .Where(x => !MapPlaces.NoHouse.Contains(x.Name) && IsAtFarm(x.Row))
            .OrderBy(x => x.Anonymous)
            .ThenBy(x => x.Row.WorktreePath is not null)
            .ThenBy(x => x.Row.WorktreePath, StringComparer.Ordinal)
            .ThenBy(x => x.Name, StringComparer.Ordinal)
            .Select((x, k) => (x.Key, k))
            .ToDictionary(x => x.Key, x => x.k);

    private static bool IsAtFarm(PresenceView row) =>
        row.Animation != SleepingAnimation && (row.Place == FarmPlace || row.Walk?.From == FarmPlace || row.Walk?.To == FarmPlace);
}
