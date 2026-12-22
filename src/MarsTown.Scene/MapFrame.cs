namespace MarsTown.Scene;

/// <summary>
/// How one scene lays out the map: the buildings in a line along tx (004 FR-029) and the view, 0 to 7, each step 45
/// degrees clockwise on screen (FR-031). Ground points turn about the ground under the middle of the default map area;
/// heights stay vertical, so whatever is drawn upward from a ground point stays upright.
/// </summary>
internal readonly record struct MapFrame(int PerRow, int View = 0)
{
    /// <summary>The ground point, in tiles, under (640, 326): the middle of the map area at the default size.</summary>
    private const double PivotX = 8.9375;
    private const double PivotY = 7.4375;

    private const double Slack = 0.01;

    /// <summary>The frame of a map with no houses past the sixth, at the default view.</summary>
    public static MapFrame Default => new(Layout.MinBuildingsPerRow);

    private double Angle => View * Math.PI / 4;

    public Tile BuildingTile(int index) => Layout.BuildingTile(index, PerRow);

    public Tile AlienSiteTile(int index) => Layout.AlienSiteTile(index, PerRow);

    public int FarmDepth(int buildingCount) => Layout.FarmDepth(buildingCount, PerRow);

    /// <summary>The farm's width along tx (008 FR-022).</summary>
    public int FarmWidth => Layout.FarmWidthFor(PerRow);

    /// <summary>The farm's top tile (008 FR-022).</summary>
    public Tile FarmTile => Layout.FarmTileFor(PerRow);

    /// <summary>The tile of the k-th figure at the farm of a colony of <paramref name="buildingCount"/> buildings (008 FR-023).</summary>
    public Tile FarmFigureTile(int k, int buildingCount) => Layout.FarmFigureTile(k, FarmDepth(buildingCount), PerRow);

    /// <summary>The screen point of the ground point (<paramref name="tx"/>, <paramref name="ty"/>), in tiles; whole pixels.</summary>
    public Point2 Project(double tx, double ty)
    {
        if (View != 0)
        {
            var (cos, sin) = (Math.Cos(Angle), Math.Sin(Angle));
            var (dx, dy) = (tx - PivotX, ty - PivotY);
            (tx, ty) = (PivotX + (dx * cos) - (dy * sin), PivotY + (dx * sin) + (dy * cos));
        }

        return new Point2(Whole(Layout.OriginX + ((tx - ty) * Layout.TileWidth / 2)), Whole(Layout.OriginY + ((tx + ty) * Layout.TileHeight / 2)));
    }

    /// <summary>The middle of a footprint of <paramref name="size"/> tiles on the ground.</summary>
    public Point2 Center(Tile tile, int size) => Project(tile.X + (size / 2.0), tile.Y + (size / 2.0));

    /// <summary>The corners of a footprint raised by <paramref name="lift"/>, clockwise on screen: top, right, bottom, left at view 0.</summary>
    public Point2[] Diamond(Tile tile, int sizeX, int sizeY, int lift) =>
        Shapes.Lift([Project(tile.X, tile.Y), Project(tile.X + sizeX, tile.Y), Project(tile.X + sizeX, tile.Y + sizeY), Project(tile.X, tile.Y + sizeY)], lift);

    public Point2[] Diamond(Tile tile, int size, int lift) => Diamond(tile, size, size, lift);

    /// <summary>As <see cref="Diamond(Tile, int, int)"/>, moved in by <paramref name="inset"/> quarter tiles on every side (012 FR-017).</summary>
    public Point2[] Inset(Tile tile, int size, int inset, int lift)
    {
        var (near, far) = (inset / 4.0, size - (inset / 4.0));
        return Shapes.Lift(
            [Project(tile.X + near, tile.Y + near), Project(tile.X + far, tile.Y + near), Project(tile.X + far, tile.Y + far), Project(tile.X + near, tile.Y + far)],
            lift);
    }

    /// <summary>The highest point on screen; for a face seen edge to edge at the top, the middle of that edge.</summary>
    public static Point2 Apex(IReadOnlyList<Point2> points)
    {
        var y = points.Min(p => p.Y);
        var top = points.Where(p => p.Y <= y + 1).ToList();
        return new Point2((top.Min(p => p.X) + top.Max(p => p.X)) / 2, y);
    }

    /// <summary>The lowest point on screen; as <see cref="Apex"/> at the bottom.</summary>
    public static Point2 Base(IReadOnlyList<Point2> points)
    {
        var y = points.Max(p => p.Y);
        var bottom = points.Where(p => p.Y >= y - 1).ToList();
        return new Point2((bottom.Min(p => p.X) + bottom.Max(p => p.X)) / 2, y);
    }

    /// <summary>How near the viewer a footprint is: larger is drawn later.</summary>
    public double Depth(Tile tile, int size)
    {
        if (View == 0)
        {
            return tile.X + tile.Y + size;
        }

        var (dx, dy) = Toward();
        return ((tile.X + (size / 2.0)) * dx) + ((tile.Y + (size / 2.0)) * dy);
    }

    /// <summary>
    /// True when the footprint <paramref name="a"/> (tile, size along tx, size along ty) lies behind <paramref name="b"/>:
    /// a line of the ground grid parts them with <paramref name="a"/> on the far side.
    /// </summary>
    public bool Behind((Tile Tile, int X, int Y) a, (Tile Tile, int X, int Y) b)
    {
        var (dx, dy) = Toward();
        return (a.Tile.X + a.X <= b.Tile.X && dx > Slack) || (b.Tile.X + b.X <= a.Tile.X && dx < -Slack)
            || (a.Tile.Y + a.Y <= b.Tile.Y && dy > Slack) || (b.Tile.Y + b.Y <= a.Tile.Y && dy < -Slack);
    }

    /// <summary>The direction on the ground toward the viewer: (1, 1) at view 0.</summary>
    private (double X, double Y) Toward() => (Math.Cos(Angle) + Math.Sin(Angle), Math.Cos(Angle) - Math.Sin(Angle));

    private static int Whole(double value) => (int)Math.Round(Math.Round(value, 6), MidpointRounding.AwayFromZero);
}
