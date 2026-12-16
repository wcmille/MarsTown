using System.Globalization;

namespace MarsTown.Scene;

/// <summary>Builds the scene for one colony state; a pure function of its input (FR-001, FR-014).</summary>
public static class SceneBuilder
{
    public const int Width = 1280;
    public const int Height = 720;
    public const int FloorHeight = 4;
    public const int PlaceholderFloors = 1;
    public const int MaxLabelChars = 24;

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
        var objects = new List<MapObject> { DataCore() };
        objects.AddRange(Houses(view.Agents));
        objects.AddRange(Buildings(view.Features));

        var ordered = objects.OrderBy(o => o.Depth).ThenBy(o => o.Tile.X).ToList();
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

    private static IEnumerable<MapObject> Houses(IReadOnlyList<AgentView> agents)
    {
        var withHouse = agents.Where(a => a.House is not null && !NoHouse.Contains(a.Name)).ToList();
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

    private static IEnumerable<MapObject> Buildings(IReadOnlyList<FeatureView> features)
    {
        var names = features.Select(f => Layout.Shorten(BuildingName(f), MaxLabelChars).Text).ToList();
        var labels = Layout.UniqueLabels(names);
        for (var i = 0; i < features.Count; i++)
        {
            yield return Building(features[i], labels[i], i);
        }
    }

    private static string BuildingName(FeatureView f)
    {
        var number = f.Number is int n ? n.ToString("000", CultureInfo.InvariantCulture) : f.Id ?? "?";
        return f.Name is null ? number : $"{number} {f.Name}";
    }

    private static MapObject Building(FeatureView feature, string label, int index)
    {
        var id = "building:" + (feature.Id ?? index.ToString(CultureInfo.InvariantCulture));
        var o = new MapObject(id, "building", Layout.BuildingTile(index), BuildingSize);
        var height = PlaceholderFloors * FloorHeight;
        var colors = new BoxColors(Palette.Blueprint, Palette.Blueprint, Palette.Blueprint, Palette.Blueprint);
        o.Body.Walls("floor_placeholder", o.Tile, BuildingSize, 0, height, colors, Fill.Outline, dashed: true);
        o.Body.Top("roof", o.Tile, BuildingSize, height, colors, Fill.Outline, dashed: true);
        var roofTop = Shapes.Diamond(o.Tile, BuildingSize, height)[0];
        o.Overlay.Label(label, roofTop.X, roofTop.Y - LabelGap, Palette.LabelBorder, Palette.LabelText);
        return o;
    }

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
    private sealed class MapObject(string id, string kind, Tile tile, int size)
    {
        public Tile Tile { get; } = tile;

        public int Size { get; } = size;

        public int Depth => Tile.X + Tile.Y + Size;

        public Shapes Body { get; } = new(id, kind);

        public Shapes Overlay { get; } = new(id, kind);
    }
}
