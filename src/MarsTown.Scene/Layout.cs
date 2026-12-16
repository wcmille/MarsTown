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
    public const int OriginX = 400;
    public const int OriginY = 160;
    public const int BuildingsPerRow = 4;
    public const int BuildingPitch = 3;
    public const int BuildingFirstX = 3;
    public const int HousePitch = 2;
    public const int HouseRowY = -6;

    private const string Ellipsis = "...";

    public const int FarmSize = 4;

    /// <summary>Watney's data core: the first spot of the house row (docs/style-guide/map.md, Growth directions).</summary>
    public static Tile DataCoreTile => new(0, HouseRowY);

    /// <summary>The farm's top tile (feature 8): in front of the data core, left of the first building column.</summary>
    public static Tile FarmTile => new(-2, 3);

    /// <summary>The screen point of a tile's top corner.</summary>
    public static Point2 Project(int tx, int ty) =>
        new(OriginX + ((tx - ty) * TileWidth / 2), OriginY + ((tx + ty) * TileHeight / 2));

    public static Tile BuildingTile(int index) =>
        new(BuildingFirstX + (BuildingPitch * (index % BuildingsPerRow)), BuildingPitch * (index / BuildingsPerRow));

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

        return new Label(text[..Math.Max(0, maxChars - Ellipsis.Length)].TrimEnd() + Ellipsis, text);
    }
}
