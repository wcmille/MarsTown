using MarsTown.Scene.Sprites;

namespace MarsTown.Scene;

/// <summary>
/// Feature 012 US5: a sprite replaces the shapes of one building part, in the same place in the drawing order. A floor
/// sprite repeats once per floor, a window or stake sprite once per window or stake; any other part gets one sprite over
/// its shapes. A part without a sprite keeps its shapes, so with no sprites the scene is unchanged (SC-007).
/// </summary>
public static partial class SceneBuilder
{
    private static readonly (SpriteKey Key, string Part, string? Companion)[] SpriteParts =
    [
        (SpriteKey.Blueprint, "blueprint", "blueprint_grid"),
        (SpriteKey.Hologram, "floor_hologram", null),
        (SpriteKey.SolidFloor, "floor_solid", null),
        (SpriteKey.OutlineFloor, "floor_outline", null),
        (SpriteKey.Roof, "roof", null),
        (SpriteKey.Cutaway, "cutaway", null),
        (SpriteKey.RoofFlag, "roof_flag", "roof_flag_pole"),
        (SpriteKey.Window, "window", null),
        (SpriteKey.Stakes, "stake", "stake_flag"),
    ];

    private static void ApplySprites(MapObject o, ISpriteSet sprites, (int Solid, int Tentative, int Outline) floors)
    {
        var items = o.Body.Items;
        var first = new Dictionary<int, List<Primitive>>();
        var drop = new HashSet<int>();
        foreach (var (key, part, companion) in SpriteParts)
        {
            if (sprites.TryGet(key) is not { } sprite)
            {
                continue;
            }

            foreach (var (indices, boxes) in SpriteUnits(o, part, companion, floors))
            {
                drop.UnionWith(indices);
                first[indices[0]] = [.. boxes.Select(b => new SpritePrimitive(items[indices[0]].ObjectId, items[indices[0]].Kind, part, key, b.TopLeft, b.Width, b.Height, sprite.Path))];
            }
        }

        if (drop.Count == 0)
        {
            return;
        }

        var result = new List<Primitive>();
        for (var i = 0; i < items.Count; i++)
        {
            result.AddRange(first.GetValueOrDefault(i) ?? []);
            if (!drop.Contains(i))
            {
                result.Add(items[i]);
            }
        }

        items.Clear();
        items.AddRange(result);
    }

    /// <summary>The groups of primitives one key replaces, each with the boxes of its sprites.</summary>
    private static IEnumerable<(List<int> Indices, List<SpriteBox> Boxes)> SpriteUnits(MapObject o, string part, string? companion, (int Solid, int Tentative, int Outline) floors)
    {
        var items = o.Body.Items;
        var mine = Enumerable.Range(0, items.Count).Where(i => items[i].Part == part || items[i].Part == companion).ToList();
        if (mine.Count == 0)
        {
            return [];
        }

        return part switch
        {
            "floor_solid" => [(mine, FloorBoxes(o.Tile, 0, floors.Solid))],
            "floor_outline" => [(mine, FloorBoxes(o.Tile, floors.Solid + floors.Tentative, floors.Outline))],
            "window" => mine.Select(i => (new List<int> { i }, new List<SpriteBox> { Bounds([items[i]]) })),
            "stake" => mine.Where(i => items[i].Part == part).Select(i => Stake(items, i)),
            _ => [(mine, [Bounds([.. mine.Select(i => items[i])])])],
        };
    }

    /// <summary>A stake and the flag drawn right after it.</summary>
    private static (List<int>, List<SpriteBox>) Stake(List<Primitive> items, int i)
    {
        List<int> unit = i + 1 < items.Count && items[i + 1].Part == "stake_flag" ? [i, i + 1] : [i];
        return (unit, [Bounds([.. unit.Select(k => items[k])])]);
    }

    /// <summary>One box per floor from <paramref name="from"/>, the band of both walls between that floor's lines.</summary>
    private static List<SpriteBox> FloorBoxes(Tile tile, int from, int count) =>
    [
        .. Enumerable.Range(from, count).Select(floor =>
        {
            var low = Shapes.Diamond(tile, Layout.BuildingSize, floor * FloorHeight);
            var high = Shapes.Diamond(tile, Layout.BuildingSize, (floor + 1) * FloorHeight);
            return new SpriteBox(new Point2(low[3].X, high[3].Y), low[1].X - low[3].X, low[2].Y - high[3].Y);
        }),
    ];

    private static SpriteBox Bounds(IReadOnlyList<Primitive> primitives)
    {
        var points = primitives.SelectMany(p => p switch
        {
            PolygonPrimitive polygon => polygon.Points.ToArray(),
            LinePrimitive line => [line.From, line.To],
            _ => [],
        }).ToList();
        var (left, top) = (points.Min(p => p.X), points.Min(p => p.Y));
        return new SpriteBox(new Point2(left, top), Math.Max(1, points.Max(p => p.X) - left), Math.Max(1, points.Max(p => p.Y) - top));
    }

    private readonly record struct SpriteBox(Point2 TopLeft, int Width, int Height);
}
