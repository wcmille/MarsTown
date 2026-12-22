using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// How one beacon kind looks on the map and in the list panel's strip (006 FR-015, style guide beacons.md): its short
/// name, its fill and its shape, never color alone. A kind not in the table is a gray square that shows its own label.
/// A new kind adds one entry to <see cref="Of"/>.
/// </summary>
/// <param name="ShortName">The name shown on hover and in the strip; null shows the beacon's own label.</param>
/// <param name="Color">The fill of the shape.</param>
/// <param name="Outline">The shape centered on a point, so many pixels wide and high each side.</param>
/// <param name="Pointed">True for a shape narrow at the top: its count sits lower and needs a wider shape.</param>
public sealed record BeaconLook(string? ShortName, Rgba Color, Func<Point2, int, int, Point2[]> Outline, bool Pointed = false)
{
    /// <summary>Pixels a pointed shape's count drops below the middle on a beacon of <see cref="Beacons.Radius"/>.</summary>
    private const int PointedDrop = 4;

    private static readonly BeaconLook Other = new(null, Palette.LabelBorder, (c, rx, ry) => Shapes.Rect(c.X - rx + 2, c.Y - ry + 2, (2 * rx) - 4, (2 * ry) - 4));

    private static readonly Dictionary<string, BeaconLook> Table = new()
    {
        ["draft-spec"] = new("Draft specs", Palette.InProgress, (c, rx, ry) => [new(c.X, c.Y - ry), new(c.X + rx, c.Y), new(c.X, c.Y + ry), new(c.X - rx, c.Y)]),
        ["question"] = new("Questions", Palette.Hologram, Shapes.Ellipse),
        ["merge"] = new("Merge decisions", Palette.Done, (c, rx, ry) => Around(c, rx, ry, 6, Math.PI / 6)),
        ["scrooge-finding"] = new("Scrooge findings", Palette.Cutaway, (c, rx, ry) => [new(c.X, c.Y - ry), new(c.X + rx, c.Y + ry), new(c.X - rx, c.Y + ry)], Pointed: true),
        ["xavier-suggestion"] = new("Xavier suggestions", Palette.Agent("Xavier", 0), (c, rx, ry) => Around(c, rx, ry, 5, -Math.PI / 2)),
        ["carol-list"] = Other with { ShortName = "Carol's list" },
    };

    /// <summary>The look of <paramref name="kind"/>: a diamond for Draft specs, a circle for questions, a hexagon for merge
    /// decisions, a triangle for Scrooge's findings, a pentagon for Xavier's suggestions, a square for any other kind.</summary>
    public static BeaconLook Of(string kind) => Table.GetValueOrDefault(kind, Other);

    /// <summary>The short name, or <paramref name="label"/> when the kind has none.</summary>
    public string Name(string label) => ShortName ?? label;

    /// <summary>Half the width of a beacon showing <paramref name="count"/>: three or more digits widen it.</summary>
    public int HalfWidth(int count)
    {
        var text = BitmapFont.Measure(count.ToString(CultureInfo.InvariantCulture), 1).Width;
        return Pointed ? Math.Max(Beacons.Radius, text + 4) : Math.Max(Beacons.Radius, (text / 2) + 8);
    }

    /// <summary>Pixels the count drops below the middle of a beacon <paramref name="ry"/> high each side.</summary>
    public int CountDrop(int ry) => Pointed ? PointedDrop * ry / Beacons.Radius : 0;

    private static Point2[] Around(Point2 c, int rx, int ry, int corners, double start) =>
        [.. Enumerable.Range(0, corners).Select(k => new Point2(
            c.X + (int)Math.Round(rx * Math.Cos(start + (2 * Math.PI * k / corners))),
            c.Y + (int)Math.Round(ry * Math.Sin(start + (2 * Math.PI * k / corners)))))];
}
