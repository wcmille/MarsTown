namespace MarsTown.Scene;

/// <summary>The colors of a box: top, left face, right face and edges.</summary>
internal readonly record struct BoxColors(Rgba Top, Rgba Left, Rgba Right, Rgba Edge);

/// <summary>Builds the primitives of one map object; every point is a whole pixel.</summary>
internal sealed class Shapes(string objectId, string kind)
{
    private Shapes(string objectId, string kind, List<Primitive> items)
        : this(objectId, kind) => Items = items;

    private Shapes(string objectId, string kind, List<Primitive> items, List<Primitive> labels)
        : this(objectId, kind, items) => Labels = labels;

    /// <summary>Pixels between the top of an object and the bottom of its label.</summary>
    public const int LabelGap = 16;

    private const int LabelPadX = 4;
    private const int LabelPadY = 3;

    public List<Primitive> Items { get; private init; } = [];

    /// <summary>What is drawn only on hover (FR-020, FR-028): the label and a full progress bar; never in <see cref="Items"/>.</summary>
    public List<Primitive> Labels { get; private init; } = [];

    /// <summary>Shapes that write into <see cref="Labels"/>, for a part drawn only on hover.</summary>
    public Shapes HoverOnly => new(objectId, kind, Labels);

    /// <summary>Shapes of a part of this object with its own id, a hover target of its own (008 FR-024), drawn in the same order.</summary>
    public Shapes Part(string partId) => new(partId, kind, Items, Labels);

    /// <summary>The four corners of a screen rectangle, clockwise from the top left.</summary>
    public static Point2[] Rect(int left, int top, int width, int height) =>
        [new(left, top), new(left + width, top), new(left + width, top + height), new(left, top + height)];

    /// <summary>The point <paramref name="num"/>/<paramref name="den"/> of the way from <paramref name="a"/> to <paramref name="b"/>, raised by <paramref name="up"/> pixels.</summary>
    public static Point2 OnWall(Point2 a, Point2 b, int num, int den, int up) =>
        new(a.X + ((b.X - a.X) * num / den), a.Y + ((b.Y - a.Y) * num / den) - up);

    /// <summary>The four screen corners of a footprint of <paramref name="size"/> tiles at view 0, raised by <paramref name="lift"/> pixels: top, right, bottom, left.</summary>
    public static Point2[] Diamond(Tile tile, int size, int lift) => MapFrame.Default.Diamond(tile, size, lift);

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

    /// <summary>
    /// The walls of a box on the <paramref name="ground"/> polygon that face the viewer, from <paramref name="bottom"/> to
    /// <paramref name="bottom"/> + <paramref name="height"/> pixels up; the left one in the left color.
    /// </summary>
    public void Walls(string part, IReadOnlyList<Point2> ground, int bottom, int height, BoxColors colors, Fill fill, bool dashed = false)
    {
        var middle = ground.Min(p => p.X) + ground.Max(p => p.X);
        foreach (var (from, to) in FrontFaces(ground))
        {
            Polygon(part, Face(from, to, bottom, height), fill, from.X + to.X <= middle ? colors.Left : colors.Right, colors.Edge, dashed);
        }
    }

    /// <summary>The <paramref name="ground"/> diamond raised by <paramref name="lift"/> pixels, as a top face.</summary>
    public void Top(string part, IReadOnlyList<Point2> ground, int lift, BoxColors colors, Fill fill, bool dashed = false) =>
        Polygon(part, Lift(ground, lift), fill, colors.Top, colors.Edge, dashed);

    /// <summary>The height of the baseboard strip along the floor of a cutaway's back face (012 FR-023).</summary>
    public const int BaseboardHeight = 4;

    /// <summary>The height of the trim strip along the top of a cutaway's back face (012 FR-023).</summary>
    public const int TrimHeight = 2;

    /// <summary>
    /// The faces of a ground polygon (corners clockwise on screen) that look away from the viewer, each from its left end
    /// to its right, ordered left to right (012 FR-021). A face seen edge on is neither a back nor a front face.
    /// </summary>
    public static List<(Point2 From, Point2 To)> BackFaces(IReadOnlyList<Point2> ground) => Faces(ground, away: true);

    /// <summary>As <see cref="BackFaces"/>, the faces that look toward the viewer.</summary>
    public static List<(Point2 From, Point2 To)> FrontFaces(IReadOnlyList<Point2> ground) => Faces(ground, away: false);

    private static List<(Point2 From, Point2 To)> Faces(IReadOnlyList<Point2> ground, bool away) =>
    [
        .. Enumerable.Range(0, ground.Count)
            .Select(i => (From: ground[i], To: ground[(i + 1) % ground.Count]))
            .Where(e => away ? e.To.X - e.From.X > 1 : e.From.X - e.To.X > 1)
            .Select(e => away ? e : (From: e.To, To: e.From))
            .OrderBy(e => e.From.X + e.To.X),
    ];

    /// <summary>The wall on the face from <paramref name="a"/> to <paramref name="b"/>, <paramref name="bottom"/> to <paramref name="bottom"/> + <paramref name="height"/> up, wound as <see cref="Walls(string, IReadOnlyList{Point2}, int, int, BoxColors, Fill, bool)"/>.</summary>
    public static Point2[] Face(Point2 a, Point2 b, int bottom, int height) =>
        [a with { Y = a.Y - bottom }, b with { Y = b.Y - bottom }, b with { Y = b.Y - bottom - height }, a with { Y = a.Y - bottom - height }];

    /// <summary>
    /// A cutaway's back walls, its inner faces, from <paramref name="bottom"/> up <paramref name="height"/> pixels, in the interior
    /// palette (012 FR-023): pale panels by face (left-back and a middle face <see cref="Palette.InteriorPanelLeft"/>, right-back
    /// <see cref="Palette.InteriorPanelRight"/>) edged <see cref="Palette.InteriorEdge"/>; an outline floor has no fill and a
    /// <see cref="Palette.InteriorTrim"/> edge; <paramref name="dashed"/> as the floor kind.
    /// </summary>
    public void BackWalls(IReadOnlyList<Point2> ground, int bottom, int height, Fill fill, bool dashed = false)
    {
        var middle = ground.Min(p => p.X) + ground.Max(p => p.X);
        foreach (var (from, to) in BackFaces(ground))
        {
            var (color, edge) = fill == Fill.Outline ? (Palette.InteriorTrim, Palette.InteriorTrim)
                : from.X + to.X <= middle ? (Palette.InteriorPanelLeft, Palette.InteriorEdge)
                : (Palette.InteriorPanelRight, Palette.InteriorEdge);
            Polygon("back_wall", Face(from, to, bottom, height), fill, color, edge, dashed);
        }
    }

    /// <summary>The baseboard along the floor and the trim along the top of each back face of a cutaway <paramref name="height"/> pixels tall (012 FR-023).</summary>
    public void BackStrips(IReadOnlyList<Point2> ground, int height)
    {
        var faces = BackFaces(ground);
        var baseboard = Math.Min(BaseboardHeight, height);
        var trim = Math.Min(TrimHeight, height);
        foreach (var (from, to) in faces)
        {
            Polygon("back_baseboard", Face(from, to, 0, baseboard), Fill.Solid, Palette.InteriorBaseboard, Palette.InteriorEdge);
        }

        foreach (var (from, to) in faces)
        {
            Polygon("back_trim", Face(from, to, height - trim, trim), Fill.Solid, Palette.InteriorTrim, Palette.InteriorTrim);
        }
    }

    /// <summary>Solid back walls <paramref name="height"/> pixels tall with their baseboard and trim: an open house, office or colony center.</summary>
    public void BackWalls(IReadOnlyList<Point2> ground, int height)
    {
        BackWalls(ground, 0, height, Fill.Solid);
        BackStrips(ground, height);
    }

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
        var hover = HoverOnly;
        hover.Polygon("label_box", Rect(left, top, width + (2 * LabelPadX), bottomY - top), Fill.Solid, Palette.LabelBox, border);
        hover.Text("label", text, new Point2(left + LabelPadX, top + LabelPadY), 1, textColor);
    }
}
