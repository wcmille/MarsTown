using System.Globalization;

namespace MarsTown.Scene;

/// <summary>Builds the scene for one colony state; a pure function of its input (FR-001, FR-014).</summary>
public static class SceneBuilder
{
    public const int Width = 1280;
    public const int Height = 720;
    public const int FloorHeight = 4;
    public const int PlaceholderFloors = 1;
    public const int FloorCap = 30;
    public const int MaxLabelChars = 24;
    public const int ProgressBarWidth = 40;

    private const int BuildingSize = 2;
    private const int HouseWallHeight = 20;
    private const int HouseRoofHeight = 14;
    private const int CorePlinthHeight = 8;
    private const int CoreHeight = 30;
    private const int LabelGap = 16;

    private static readonly HashSet<string> NoHouse = new(StringComparer.OrdinalIgnoreCase) { "Watney" };

    public static Scene Build(ColonyView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var housed = view.Agents.Where(a => a.House is not null && !NoHouse.Contains(a.Name)).ToList();
        var places = AgentPlaces(view, housed);
        var objects = new List<MapObject> { DataCore() };
        objects.AddRange(Houses(housed));
        objects.AddRange(Buildings(view.Features, places.Select(p => p.Building).OfType<int>().ToHashSet()));
        objects.AddRange(places.Select(p => AgentFigure(view.Agents[p.AgentIndex], p.AgentIndex, p.Building, p.HouseIndex)));

        var ordered = objects.OrderBy(o => o.Depth).ThenBy(o => o.Tile.X).ThenBy(o => o.Rank).ToList();
        List<Primitive> primitives = [.. Ground(ordered), .. ordered.SelectMany(o => o.Body.Items), .. ordered.SelectMany(o => o.Overlay.Items)];
        return new Scene(Width, Height, [.. primitives], null);
    }

    private static MapObject DataCore()
    {
        var o = new MapObject("data-core", "data-core", Layout.DataCoreTile, 1);
        var colors = new BoxColors(Palette.CoreTop, Palette.CoreLeft, Palette.CoreRight, Palette.Edge);
        o.Body.Walls("plinth", o.Tile, 1, 0, CorePlinthHeight, colors, Fill.Solid);
        o.Body.Top("plinth", o.Tile, 1, CorePlinthHeight, colors, Fill.Solid);

        var top = Layout.Project(o.Tile.X, o.Tile.Y);
        var baseCenter = new Point2(top.X, top.Y + (Layout.TileHeight / 2) - CorePlinthHeight);
        var lidCenter = new Point2(baseCenter.X, baseCenter.Y - CoreHeight);
        const int rx = 18, ry = 9;
        var lower = Shapes.Ellipse(baseCenter, rx, ry).Where(p => p.Y >= baseCenter.Y).OrderBy(p => p.X).ToList();
        Point2[] body = [new(lidCenter.X - rx, lidCenter.Y), .. lower, new(lidCenter.X + rx, lidCenter.Y)];
        o.Body.Polygon("core", body, Fill.Solid, Palette.CoreBody, Palette.CoreLid);
        o.Body.Polygon("core_lid", Shapes.Ellipse(lidCenter, rx, ry), Fill.Solid, Palette.CoreLid, Palette.CoreGlow);
        o.Body.Polygon("core_glow", Shapes.Ellipse(lidCenter, 8, 4), Fill.Solid, Palette.CoreGlow, Palette.CoreGlow);
        o.Overlay.Label("Watney · data core", top.X, lidCenter.Y - ry - LabelGap + 6, Palette.CoreLid, Palette.CoreLabel);
        return o;
    }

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

    private static IEnumerable<MapObject> Houses(List<AgentView> withHouse)
    {
        var labels = Layout.UniqueLabels(withHouse.Select(a => a.Name).ToList());
        for (var i = 0; i < withHouse.Count; i++)
        {
            yield return House(withHouse[i], labels[i], i);
        }
    }

    private static MapObject House(AgentView agent, string label, int index)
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
        var apex = new Point2(eaves[0].X, (eaves[0].Y + eaves[2].Y) / 2 - HouseRoofHeight);
        var light = color;
        var dark = Palette.Shade(color, 80);
        o.Body.Polygon("roof", [eaves[0], eaves[1], apex], Fill.Solid, light, Palette.Edge);
        o.Body.Polygon("roof", [eaves[3], eaves[0], apex], Fill.Solid, light, Palette.Edge);
        o.Body.Polygon("roof", [eaves[3], eaves[2], apex], Fill.Solid, dark, Palette.Edge);
        o.Body.Polygon("roof", [eaves[2], eaves[1], apex], Fill.Solid, Palette.Shade(color, 65), Palette.Edge);
        o.Overlay.Label(label, apex.X, apex.Y - 4, color, Palette.LabelText);
        return o;
    }

    private static IEnumerable<MapObject> Buildings(IReadOnlyList<FeatureView> features, HashSet<int> occupied)
    {
        var names = features.Select(f => Layout.Shorten(BuildingName(f), MaxLabelChars).Text).ToList();
        var labels = Layout.UniqueLabels(names);
        for (var i = 0; i < features.Count; i++)
        {
            yield return Building(features[i], labels[i], i, occupied.Contains(i));
        }
    }

    private static string BuildingName(FeatureView f)
    {
        var number = f.Number is int n ? n.ToString("000", CultureInfo.InvariantCulture) : f.Id ?? "?";
        return f.Name is null ? number : $"{number} {f.Name}";
    }

    /// <summary>
    /// Solid and outline floors (FR-003): one floor per task up to the cap; above it the solid part is
    /// cap x done / total, rounded down (docs/mockups/README.md). A feature without tasks has neither.
    /// </summary>
    public static (int Solid, int Outline) Floors(int done, int remaining)
    {
        done = Math.Max(0, done);
        var total = done + Math.Max(0, remaining);
        if (total <= FloorCap)
        {
            return (done, total - done);
        }

        var solid = (int)((long)FloorCap * done / total);
        return (solid, FloorCap - solid);
    }

    private static MapObject Building(FeatureView feature, string label, int index, bool agentInside)
    {
        var id = "building:" + (feature.Id ?? index.ToString(CultureInfo.InvariantCulture));
        var o = new MapObject(id, "building", Layout.BuildingTile(index), BuildingSize);
        var (solid, outline) = feature.PlaceholderHeight ? (0, 0) : Floors(feature.TasksDone, feature.TasksRemaining);
        var height = solid + outline == 0 ? PlaceholderFloors * FloorHeight : (solid + outline) * FloorHeight;
        if (solid + outline == 0)
        {
            var blueprint = new BoxColors(Palette.Blueprint, Palette.Blueprint, Palette.Blueprint, Palette.Blueprint);
            o.Body.Walls("floor_placeholder", o.Tile, BuildingSize, 0, height, blueprint, Fill.Outline, dashed: true);
            Roof(o, height, blueprint, Fill.Outline, dashed: true, agentInside);
        }
        else
        {
            DrawFloors(o, solid, outline, agentInside);
        }

        var roofTop = Shapes.Diamond(o.Tile, BuildingSize, height)[0];
        var total = feature.TasksDone + feature.TasksRemaining;
        var text = feature.PlaceholderHeight || total == 0 ? label : $"{label} · {total} {(total == 1 ? "task" : "tasks")}";
        o.Overlay.Label(text, roofTop.X, roofTop.Y - LabelGap, Palette.LabelBorder, Palette.LabelText);
        ProgressBar(o.Overlay, feature.Progress, roofTop.X, roofTop.Y - LabelGap + 4);
        return o;
    }

    private static void DrawFloors(MapObject o, int solid, int outline, bool agentInside)
    {
        var solidColors = new BoxColors(Palette.BuildingTop, Palette.BuildingLeft, Palette.BuildingRight, Palette.Edge);
        var holoColors = new BoxColors(Palette.Hologram, Palette.Hologram, Palette.Hologram, Palette.Hologram);
        var solidHeight = solid * FloorHeight;
        var total = (solid + outline) * FloorHeight;
        if (solid > 0)
        {
            o.Body.Walls("floor_solid", o.Tile, BuildingSize, 0, solidHeight, solidColors, Fill.Solid);
            if (outline > 0)
            {
                o.Body.Top("floor_solid", o.Tile, BuildingSize, solidHeight, solidColors, Fill.Solid);
            }
        }

        if (outline > 0)
        {
            o.Body.Walls("floor_outline", o.Tile, BuildingSize, solidHeight, outline * FloorHeight, holoColors, Fill.Outline);
        }

        for (var floor = 1; floor < solid + outline; floor++)
        {
            var at = Shapes.Diamond(o.Tile, BuildingSize, floor * FloorHeight);
            var color = floor < solid ? Palette.FloorLineSolid : Palette.FloorLineOutline;
            o.Body.Line("floor_line", at[3], at[2], color, faint: true);
            o.Body.Line("floor_line", at[2], at[1], color, faint: true);
        }

        var roof = outline > 0 ? holoColors : solidColors;
        Roof(o, total, roof, outline > 0 ? Fill.Outline : Fill.Solid, dashed: false, agentInside);
    }

    /// <summary>The roof, or with an agent inside the cutaway placeholder: an open, dashed roof line (FR-007).</summary>
    private static void Roof(MapObject o, int height, BoxColors colors, Fill fill, bool dashed, bool agentInside)
    {
        if (agentInside)
        {
            o.Body.Polygon("cutaway", Shapes.Diamond(o.Tile, BuildingSize, height), Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
            return;
        }

        o.Body.Top("roof", o.Tile, BuildingSize, height, colors, fill, dashed);
    }

    /// <summary>The progress bar draws the model's progress as given (FR-004), with the percent as text.</summary>
    private static void ProgressBar(Shapes s, double progress, int centerX, int top)
    {
        progress = double.IsNaN(progress) ? 0 : Math.Clamp(progress, 0, 1);
        var left = centerX - (ProgressBarWidth / 2);
        s.Polygon("progress_bar", Rect(left - 1, top - 1, ProgressBarWidth + 2, 6), Fill.Solid, Palette.LabelBox, Palette.BarBorder);
        var width = (int)Math.Round(progress * ProgressBarWidth, MidpointRounding.AwayFromZero);
        if (width > 0)
        {
            s.Polygon("progress_fill", Rect(left, top, width, 4), Fill.Solid, progress >= 1 ? Palette.Done : Palette.InProgress, progress >= 1 ? Palette.Done : Palette.InProgress);
        }

        var percent = (int)Math.Round(progress * 100, MidpointRounding.AwayFromZero);
        s.Text("progress_text", percent.ToString(CultureInfo.InvariantCulture) + "%", new Point2(left + ProgressBarWidth + 5, top - 2), 1, Palette.PercentText);
    }

    private static Point2[] Rect(int left, int top, int width, int height) =>
        [new(left, top), new(left + width, top), new(left + width, top + height), new(left, top + height)];

    private static IEnumerable<Primitive> Ground(IReadOnlyList<MapObject> objects)
    {
        var minX = Math.Min(-2, objects.Min(o => o.Tile.X) - 1);
        var minY = Math.Min(-5, objects.Min(o => o.Tile.Y) - 2);
        var maxX = objects.Max(o => o.Tile.X + o.Size) + 2;
        var maxY = Math.Max(4, objects.Max(o => o.Tile.Y + o.Size) + 2);
        var ground = new Shapes("ground", "ground");
        var corners = new Tile(minX, minY);
        var size = new Tile(maxX - minX, maxY - minY);
        Point2 P(int x, int y) => Layout.Project(x, y);
        Point2 Down(Point2 p) => p with { Y = p.Y + 12 };
        var (t, r, b, l) = (P(corners.X, corners.Y), P(corners.X + size.X, corners.Y), P(corners.X + size.X, corners.Y + size.Y), P(corners.X, corners.Y + size.Y));
        ground.Polygon("ground_edge", [l, b, Down(b), Down(l)], Fill.Solid, Palette.GroundLeft, Palette.Edge);
        ground.Polygon("ground_edge", [b, r, Down(r), Down(b)], Fill.Solid, Palette.GroundRight, Palette.Edge);
        ground.Polygon("ground", [t, r, b, l], Fill.Solid, Palette.GroundTop, Palette.Edge);
        for (var x = corners.X + 1; x < corners.X + size.X; x++)
        {
            ground.Line("grid", P(x, corners.Y), P(x, corners.Y + size.Y), Palette.GroundGrid);
        }

        for (var y = corners.Y + 1; y < corners.Y + size.Y; y++)
        {
            ground.Line("grid", P(corners.X, y), P(corners.X + size.X, y), Palette.GroundGrid);
        }

        var background = new Shapes("background", "background");
        background.Polygon("background", [new(0, 0), new(Width, 0), new(Width, Height), new(0, Height)], Fill.Solid, Palette.Background, Palette.Background);
        return [.. background.Items, .. ground.Items];
    }

    /// <summary>One drawn object: its body is drawn in depth order, its overlay (labels) after every body.</summary>
    private sealed class MapObject(string id, string kind, Tile tile, int size, int rank = 0)
    {
        public Tile Tile { get; } = tile;

        /// <summary>Among objects on the same footprint, higher ranks are drawn later (an agent inside a building).</summary>
        public int Rank { get; } = rank;

        public int Size { get; } = size;

        public int Depth => Tile.X + Tile.Y + Size;

        public Shapes Body { get; } = new(id, kind);

        public Shapes Overlay { get; } = new(id, kind);
    }
}
