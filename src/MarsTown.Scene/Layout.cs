using System.Globalization;

namespace MarsTown.Scene;

/// <summary>A screen point in whole pixels.</summary>
public readonly record struct Point2(int X, int Y);

/// <summary>A map tile.</summary>
public readonly record struct Tile(int X, int Y);

/// <summary>A label as drawn, and the full name it stands for.</summary>
public sealed record Label(string Text, string FullName);

/// <summary>Fixed isometric geometry (data-model.md Geometry): the same colony always gives the same points.</summary>
public static class Layout
{
    public const int TileWidth = 64;
    public const int TileHeight = 32;
    /// <summary>The screen point of tile (0, 0), Watney's data core: tiles are in Watney coordinates (decided 2026-12-16).</summary>
    public const int OriginX = 592;
    public const int OriginY = 64;
    /// <summary>The fewest buildings in a line along tx, and the number with up to 6 houses (FR-029).</summary>
    public const int MinBuildingsPerRow = 4;
    public const int BuildingPitch = 3;
    public const int BuildingFirstX = 3;

    /// <summary>The first building row's ty: 8, four tiles of ground below the offices (developer 2026-12-16, first row +2 in ty).</summary>
    public const int BuildingFirstY = 8;
    public const int HousePitch = 2;
    public const int HouseRowY = 0;

    /// <summary>A building's footprint in tiles along each side.</summary>
    internal const int BuildingSize = 2;

    /// <summary>The height of one building floor in pixels.</summary>
    internal const int FloorHeight = 4;

    private const string Ellipsis = "...";

    /// <summary>The colony center's footprint in tiles along each side (004 US10, D5).</summary>
    public const int ColonyCenterSize = 2;

    /// <summary>The colony center: tile (0, 2), just below Watney's data core (004 US10, FR-024; developer 2026-12-16, "Colony center should be at 0,2").</summary>
    public static Tile ColonyCenterTile => new(0, 2);

    /// <summary>Watney's data core: tile (0, 0), the origin of Watney coordinates and the first spot of the house row (docs/style-guide/map.md, Growth directions).</summary>
    public static Tile DataCoreTile => new(0, 0);

    /// <summary>
    /// The farm's top tile (feature 8; docs/style-guide/map.md "Growth directions"): up and left of the first building
    /// column on screen. Its near edge is fixed at tx = -2, so a larger farm grows toward smaller tx, which is up and
    /// left; it starts at ty 4, clear of the house row (<see cref="HouseRowY"/> and the agents' tiles below it) and of
    /// the buildings (tx <see cref="BuildingFirstX"/> and up). It takes no bearing from the data core.
    /// </summary>
    public static Tile FarmTile => new(FarmNearEdgeX - FarmWidth, FarmTopY);

    /// <summary>The farm's width in tiles along tx with the fewest buildings in a line (008 FR-018); see <see cref="FarmWidthFor"/>.</summary>
    public const int FarmWidth = 4;

    /// <summary>
    /// The farm's width with <paramref name="perRow"/> buildings in a line (008 FR-022): it gains as many tiles along tx as
    /// the building line gains over <see cref="MinBuildingsPerRow"/>.
    /// </summary>
    public static int FarmWidthFor(int perRow) => FarmWidth + (BuildingPitch * (Math.Max(MinBuildingsPerRow, perRow) - MinBuildingsPerRow));

    /// <summary>The farm's top tile with <paramref name="perRow"/> buildings in a line (008 FR-022): its near edge stays at tx -2.</summary>
    public static Tile FarmTileFor(int perRow) => new(FarmNearEdgeX - FarmWidthFor(perRow), FarmTopY);

    /// <summary>The farm's depth with one row of buildings or none: the 4 by 4 farm.</summary>
    public const int FarmMinDepth = 4;

    /// <summary>
    /// The farm's depth in tiles along ty (008 FR-018, plan "Farm depth"): its near edge is level with the far edge of the
    /// last building row, and it is never under <see cref="FarmMinDepth"/>. The last row counts in full (decision D2); no cap (D1).
    /// </summary>
    public static int FarmDepth(int buildingCount, int perRow = MinBuildingsPerRow)
    {
        var rows = (Math.Max(0, buildingCount) + perRow - 1) / perRow;
        var farEdge = BuildingFirstY + (BuildingPitch * (rows - 1)) + BuildingSize;
        return rows == 0 ? FarmMinDepth : Math.Max(FarmMinDepth, farEdge - FarmTopY);
    }

    private const int FarmNearEdgeX = -2;

    private const int FarmTopY = 4;

    /// <summary>Tiles between two sites' top corners along ty: a 4-tile site and a 1-tile gap.</summary>
    public const int AlienSitePitch = 5;

    /// <summary>The first alien attack site's ty: level with the first building row.</summary>
    public const int AlienSiteFirstY = BuildingFirstY;

    public const int AlienSiteSize = 4;

    /// <summary>At most this many sites are drawn (009 D10).</summary>
    public const int MaxAlienSites = 6;

    /// <summary>
    /// The top tile of alien site <paramref name="index"/>: (3N + 3, 8 + 5 x index), just past the last building column
    /// (004 FR-030), each next site down and left on screen (009 FR-018).
    /// </summary>
    public static Tile AlienSiteTile(int index, int perRow = MinBuildingsPerRow) => new(BuildingFirstX + (BuildingPitch * perRow), AlienSiteFirstY + (AlienSitePitch * index));

    /// <summary>The offices of feature 014 are 2 by 2 tiles.</summary>
    public const int WorkplaceSize = 2;

    /// <summary>
    /// The top tile of the office of <paramref name="type"/> (014 T055, amended workplaces.png panel 1b, approved 2026-12-16): the audit
    /// office at (4, 2) and the review office at (8, 2) in Watney coordinates (moved along tx for the colony center at (0, 2), developer 2026-12-16), below the first houses; null for a
    /// type with no office.
    /// </summary>
    public static Tile? WorkplaceTile(string type) => type switch
    {
        "audit-office" => new Tile(4, 2),
        "review-office" => new Tile(8, 2),
        _ => null,
    };

    /// <summary>
    /// The farm tile the k-th figure at the 4 by 4 farm stands on (014 research R13); see <see cref="FarmFigureTile(int, int)"/>.
    /// </summary>
    public static Tile FarmFigureTile(int k) => FarmFigureTile(k, FarmMinDepth);

    /// <summary>
    /// The farm tile the k-th figure stands on when the farm is <paramref name="depth"/> tiles deep (014 research R13, 008 FR-021):
    /// ty ascending, then tx descending, from the near corner (<see cref="FarmTile"/>.X + <see cref="FarmWidth"/> - 1,
    /// <see cref="FarmTile"/>.Y); wraps after every tile. The first 16 tiles do not depend on the depth.
    /// </summary>
    public static Tile FarmFigureTile(int k, int depth)
    {
        var tiles = FarmWidth * Math.Max(FarmMinDepth, depth);
        var slot = ((k % tiles) + tiles) % tiles;
        return new Tile(FarmTile.X + FarmWidth - 1 - (slot % FarmWidth), FarmTile.Y + (slot / FarmWidth));
    }

    /// <summary>As <see cref="FarmFigureTile(int, int)"/> on the farm as wide as <paramref name="perRow"/> buildings in a line (008 FR-023).</summary>
    public static Tile FarmFigureTile(int k, int depth, int perRow)
    {
        depth = Math.Max(FarmMinDepth, depth);
        var added = FarmWidthFor(perRow) - FarmWidth;
        var near = FarmWidth * depth;
        var tiles = near + (added * depth);
        var slot = ((k % tiles) + tiles) % tiles;
        if (slot < near)
        {
            return FarmFigureTile(slot, depth);
        }

        slot -= near;
        return new Tile(FarmTile.X - 1 - (slot % added), FarmTopY + (slot / added));
    }

    /// <summary>The screen point of a tile's top corner.</summary>
    public static Point2 Project(int tx, int ty) =>
        new(OriginX + ((tx - ty) * TileWidth / 2), OriginY + ((tx + ty) * TileHeight / 2));

    /// <summary>A feature building's margin on its lot, in quarter tiles (012 US6, D1).</summary>
    public const int BuildingInset = 1;

    /// <summary>The screen point of a corner given in quarter tiles: whole pixels, 16 px by 8 px per quarter.</summary>
    public static Point2 ProjectQuarter(int qx, int qy) =>
        new(OriginX + ((qx - qy) * TileWidth / 8), OriginY + ((qx + qy) * TileHeight / 8));

    /// <summary>
    /// The diamond of building <paramref name="tile"/>'s body raised by <paramref name="lift"/>: its lot moved in by
    /// <see cref="BuildingInset"/> on every side (012 FR-017); top, right, bottom, left.
    /// </summary>
    public static Point2[] BuildingBody(Tile tile, int lift = 0) => MapFrame.Default.Inset(tile, BuildingSize, BuildingInset, lift);

    public static Tile BuildingTile(int index, int perRow = MinBuildingsPerRow) =>
        new(BuildingFirstX + (BuildingPitch * (index % perRow)), BuildingFirstY + (BuildingPitch * (index / perRow)));

    /// <summary>The buildings in a line along tx with <paramref name="houses"/> houses (FR-029): the smallest N with 3N + 2 &gt; 2H + 1, so the last building's far edge passes the last house's.</summary>
    public static int BuildingsPerRow(int houses) =>
        Math.Max(MinBuildingsPerRow, (((2 * houses) - 1) / BuildingPitch) + 1);

    /// <summary>The houses follow the data core along its row.</summary>
    public static Tile HouseTile(int index) => new(HousePitch * (index + 1), HouseRowY);

    /// <summary>Repeated labels get " (2)", " (3)" in the order given; the first keeps its text.</summary>
    public static IReadOnlyList<string> UniqueLabels(IReadOnlyList<string> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var result = new List<string>(labels.Count);
        foreach (var label in labels)
        {
            var count = seen.GetValueOrDefault(label) + 1;
            seen[label] = count;
            result.Add(count == 1 ? label : string.Create(CultureInfo.InvariantCulture, $"{label} ({count})"));
        }

        return result;
    }

    /// <summary>Shortens a label to at most <paramref name="maxChars"/> characters, ending in "...".</summary>
    public static Label Shorten(string text, int maxChars)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length <= maxChars)
        {
            return new Label(text, text);
        }

        if (maxChars <= Ellipsis.Length)
        {
            return new Label(text[..Math.Max(0, maxChars)], text);
        }

        return new Label(text[..(maxChars - Ellipsis.Length)].TrimEnd() + Ellipsis, text);
    }
}
