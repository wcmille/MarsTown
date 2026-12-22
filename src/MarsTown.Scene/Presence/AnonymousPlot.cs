namespace MarsTown.Scene;

/// <summary>The farm plot an anonymous agent's file stands on (017 FR-003, research R4).</summary>
public static class AnonymousPlot
{
    /// <summary>
    /// The plot whose path is <paramref name="file"/>, or the grouped plot it is a member of, ignoring case and slash
    /// direction; null for no file, no match, no farm, an empty farm and a stale one (the figure then stands at the
    /// farm's own spot).
    /// </summary>
    public static string? Find(string? file, FarmLayer? farm)
    {
        if (file is null || farm is null || farm.Stale)
        {
            return null;
        }

        var key = Key(file);
        return farm.Marks.Select(m => m.Plot).OfType<string>().FirstOrDefault(plot => Key(plot) == key)
            ?? farm.Members.FirstOrDefault(m => Key(m.File) == key)?.Plot;
    }

    /// <summary>The middle of <paramref name="plot"/>'s panes in the farm's unit square; null when it has none.</summary>
    public static UnitPoint? Middle(string plot, FarmLayer farm)
    {
        ArgumentNullException.ThrowIfNull(farm);
        var points = farm.Marks.Where(m => m.Plot == plot && m.Kind == FarmMarkKind.Pane).SelectMany(m => m.Points).ToList();
        return points.Count == 0
            ? null
            : new UnitPoint((points.Min(p => p.U) + points.Max(p => p.U)) / 2, (points.Min(p => p.V) + points.Max(p => p.V)) / 2);
    }

    private static string Key(string path) => path.Replace('\\', '/').ToUpperInvariant();
}
