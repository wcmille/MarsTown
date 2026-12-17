namespace MarsTown.Scene;

/// <summary>The colors of a box: top, left face, right face and edges.</summary>
internal readonly record struct BoxColors(Rgba Top, Rgba Left, Rgba Right, Rgba Edge);

/// <summary>Builds the primitives of one map object; every point is a whole pixel.</summary>
internal sealed class Shapes(string objectId, string kind)
{
    private Shapes(string objectId, string kind, List<Primitive> items)
        : this(objectId, kind) => Items = items;

    /// <summary>Pixels between the top of an object and the bottom of its label.</summary>
    public const int LabelGap = 16;

    private const int LabelPadX = 4;
    private const int LabelPadY = 3;

    public List<Primitive> Items { get; private init; } = [];

    /// <summary>What is drawn only on hover (FR-020, FR-028): the label and a full progress bar; never in <see cref="Items"/>.</summary>
    public List<Primitive> Labels { get; } = [];

    /// <summary>Shapes that write into <see cref="Labels"/>, for a part drawn only on hover.</summary>
    public Shapes HoverOnly => new(objectId, kind, Labels);

    /// <summary>The four corners of a screen rectangle, clockwise from the top left.</summary>
    public static Point2[] Rect(int left, int top, int width, int height) =>
        [new(left, top), new(left + width, top), new(left + width, top + height), new(left, top + height)];

    /// <summary>The point <paramref name="num"/>/<paramref name="den"/> of the way from <paramref name="a"/> to <paramref name="b"/>, raised by <paramref name="up"/> pixels.</summary>
    public static Point2 OnWall(Point2 a, Point2 b, int num, int den, int up) =>
        new(a.X + ((b.X - a.X) * num / den), a.Y + ((b.Y - a.Y) * num / den) - up);

    /// <summary>The four screen corners of a footprint of <paramref name="size"/> tiles, raised by <paramref name="lift"/> pixels: top, right, bottom, left.</summary>
    public static Point2[] Diamond(Tile tile, int size, int lift) => Diamond(tile, size, size, lift);

    /// <summary>As <see cref="Diamond(Tile, int, int)"/> for a footprint <paramref name="sizeX"/> tiles along tx and <paramref name="sizeY"/> along ty.</summary>
    public static Point2[] Diamond(Tile tile, int sizeX, int sizeY, int lift)
    {
        Point2 Up(Point2 p) => new(p.X, p.Y - lift);
        return
        [
            Up(Layout.Project(tile.X, tile.Y)),
            Up(Layout.Project(tile.X + sizeX, tile.Y)),
            Up(Layout.Project(tile.X + sizeX, tile.Y + sizeY)),
            Up(Layout.Project(tile.X, tile.Y + sizeY)),
        ];
    }

    /// <summary>
    /// The diamond of a footprint of <paramref name="size"/> tiles moved in by <paramref name="inset"/> quarter tiles on every
    /// side and raised by <paramref name="lift"/> pixels: top, right, bottom, left, in whole pixels.
    /// </summary>
    public static Point2[] Inset(Tile tile, int size, int inset, int lift)
    {
        var (near, far) = (inset, (4 * size) - inset);
        var (qx, qy) = (4 * tile.X, 4 * tile.Y);
        return Lift(
            [
                Layout.ProjectQuarter(qx + near, qy + near),
                Layout.ProjectQuarter(qx + far, qy + near),
                Layout.ProjectQuarter(qx + far, qy + far),
                Layout.ProjectQuarter(qx + near, qy + far),
            ],
            lift);
    }

    /// <summary>The points raised by <paramref name="lift"/> pixels.</summary>
    public static Point2[] Lift(IReadOnlyList<Point2> points, int lift) => [.. points.Select(p => p with { Y = p.Y - lift })];

    /// <summary>A whole-pixel ellipse as a convex polygon of 16 points.</summary>
    public static Point2[] Ellipse(Point2 center, int rx, int ry)
    {
        var points = new Point2[16];
        for (var k = 0; k < points.Length; k++)
        {
            var angle = 2 * Math.PI * k / points.Length;
            points[k] = new Point2(center.X + (int)Math.Round(rx * Math.Cos(angle)), center.Y + (int)Math.Round(ry * Math.Sin(angle)));
        }

        return points;
    }

    public void Polygon(string part, IEnumerable<Point2> points, Fill fill, Rgba color, Rgba outline, bool dashed = false) =>
        Items.Add(new PolygonPrimitive(objectId, kind, part, [.. points], fill, color, outline, dashed));

    public void Line(string part, Point2 from, Point2 to, Rgba color, bool dashed = false, bool faint = false) =>
        Items.Add(new LinePrimitive(objectId, kind, part, from, to, color, dashed, faint));

    public void Text(string part, string text, Point2 position, int scale, Rgba color) =>
        Items.Add(new TextPrimitive(objectId, kind, part, text, position, scale, color));

    /// <summary>The two visible walls of a box on a footprint, from <paramref name="bottom"/> to <paramref name="bottom"/> + <paramref name="height"/> pixels up.</summary>
    public void Walls(string part, Tile tile, int size, int bottom, int height, BoxColors colors, Fill fill, bool dashed = false) =>
        Walls(part, Diamond(tile, size, 0), bottom, height, colors, fill, dashed);

    /// <summary>The two visible walls of a box on the <paramref name="ground"/> diamond (top, right, bottom, left).</summary>
    public void Walls(string part, IReadOnlyList<Point2> ground, int bottom, int height, BoxColors colors, Fill fill, bool dashed = false)
    {
        var low = Lift(ground, bottom);
        var high = Lift(ground, bottom + height);
        Polygon(part, [low[3], low[2], high[2], high[3]], fill, colors.Left, colors.Edge, dashed);
        Polygon(part, [low[2], low[1], high[1], high[2]], fill, colors.Right, colors.Edge, dashed);
    }

    /// <summary>The top face of a footprint raised by <paramref name="lift"/> pixels.</summary>
    public void Top(string part, Tile tile, int size, int lift, BoxColors colors, Fill fill, bool dashed = false) =>
        Top(part, Diamond(tile, size, 0), lift, colors, fill, dashed);

    /// <summary>The <paramref name="ground"/> diamond raised by <paramref name="lift"/> pixels, as a top face.</summary>
    public void Top(string part, IReadOnlyList<Point2> ground, int lift, BoxColors colors, Fill fill, bool dashed = false) =>
        Polygon(part, Lift(ground, lift), fill, colors.Top, colors.Edge, dashed);

    /// <summary>True for the parts <see cref="Label"/> draws.</summary>
    public static bool IsLabelPart(string part) => part is "label" or "label_box";

    /// <summary>
    /// A name label, drawn only on hover (FR-020): a dark box with a colored border and text, centered on
    /// <paramref name="centerX"/>, its bottom at <paramref name="bottomY"/>. It goes into <see cref="Labels"/>; this is
    /// the one path a label is drawn by (FR-022).
    /// </summary>
    public void Label(string text, int centerX, int bottomY, Rgba border, Rgba textColor)
    {
        var (width, height) = BitmapFont.Measure(text, 1);
        var left = centerX - (width / 2) - LabelPadX;
        var top = bottomY - height - (2 * LabelPadY);
        var right = left + width + (2 * LabelPadX);
        var hover = HoverOnly;
        hover.Polygon("label_box", [new(left, top), new(right, top), new(right, bottomY), new(left, bottomY)], Fill.Solid, Palette.LabelBox, border);
        hover.Text("label", text, new Point2(left + LabelPadX, top + LabelPadY), 1, textColor);
    }
}
