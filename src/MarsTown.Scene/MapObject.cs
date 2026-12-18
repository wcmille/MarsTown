namespace MarsTown.Scene;

/// <summary>
/// One drawn object: its body is drawn in depth order, its overlay (labels) after every body. Its footprint is
/// <paramref name="size"/> tiles along tx and <paramref name="sizeY"/> (default <paramref name="size"/>) along ty.
/// </summary>
internal sealed class MapObject(MapFrame frame, string id, string kind, Tile tile, int size, int rank = 0, int? sizeY = null)
{
    public MapFrame Frame { get; } = frame;

    public string Id { get; } = id;

    public string Kind { get; } = kind;

    public Tile Tile { get; } = tile;

    public int Size { get; } = size;

    /// <summary>The footprint along ty: <see cref="Size"/> but for the farm, which grows with the building rows (008 US5).</summary>
    public int SizeY { get; } = sizeY ?? size;

    /// <summary>Among objects on the same footprint, higher ranks are drawn later (an agent inside a building).</summary>
    public int Rank { get; } = rank;

    public double Depth => Frame.Depth(Tile, Size);

    /// <summary>A figure's feet on screen: of the figures on one footprint, the lower ones are drawn later.</summary>
    public int Front { get; set; }

    /// <summary>The footprint on the ground, its corners clockwise on screen.</summary>
    public Point2[] Ground => Frame.Diamond(Tile, Size, SizeY, 0);

    public Shapes Body { get; } = new(id, kind);

    public Shapes Overlay { get; } = new(id, kind);

    /// <summary>
    /// The stale mark: a hatched footprint raised by <paramref name="lift"/> (or the given <paramref name="area"/>, a building's
    /// inset body, 012 US6) and the word STALE, so it never relies on color (FR-008, FR-016).
    /// </summary>
    public void StaleMark(int lift, Point2 textCenter, Point2[]? area = null)
    {
        Body.Polygon("stale_mark", area ?? Frame.Diamond(Tile, Size, SizeY, lift), Fill.Hatch, Palette.Stale, Palette.Stale);
        var (width, _) = BitmapFont.Measure("STALE", 1);
        Overlay.Polygon("stale_box", Shapes.Rect(textCenter.X - (width / 2) - 2, textCenter.Y - 2, width + 4, 11), Fill.Solid, Palette.LabelBox, Palette.Stale);
        Overlay.Text("stale_text", "STALE", new Point2(textCenter.X - (width / 2), textCenter.Y), 1, Palette.Stale);
    }
}
