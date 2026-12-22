using System.Runtime.CompilerServices;

namespace MarsTown.Scene;

/// <summary>The farm plot an anonymous agent's file stands on (017 FR-003, research R4).</summary>
public static class AnonymousPlot
{
    /// <summary>Each farm's plots by path key and their middles, built once per farm.</summary>
    private static readonly ConditionalWeakTable<FarmLayer, Index> Indexes = [];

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

        var index = IndexOf(farm);
        var key = Key(file);
        return index.Plots.TryGetValue(key, out var plot) ? plot : index.Members.GetValueOrDefault(key);
    }

    /// <summary>The middle of <paramref name="plot"/>'s panes in the farm's unit square; null when it has none.</summary>
    public static UnitPoint? Middle(string plot, FarmLayer farm)
    {
        ArgumentNullException.ThrowIfNull(farm);
        return IndexOf(farm).Middles.TryGetValue(plot, out var middle) ? middle : null;
    }

    /// <summary>The first plot of each path key, the first group of each member's key, and each plot's middle.</summary>
    private sealed record Index(Dictionary<string, string> Plots, Dictionary<string, string> Members, Dictionary<string, UnitPoint> Middles);

    private static Index IndexOf(FarmLayer farm) => Indexes.GetValue(farm, Build);

    private static Index Build(FarmLayer farm)
    {
        var plots = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var plot in farm.Marks.Select(m => m.Plot).OfType<string>())
        {
            plots.TryAdd(Key(plot), plot);
        }

        var members = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var member in farm.Members)
        {
            members.TryAdd(Key(member.File), member.Plot);
        }

        var middles = farm.Marks
            .Where(m => m.Plot is not null && m.Kind == FarmMarkKind.Pane)
            .GroupBy(m => m.Plot!, StringComparer.Ordinal)
            .Select(g => (Plot: g.Key, Points: g.SelectMany(m => m.Points).ToList()))
            .Where(g => g.Points.Count > 0)
            .ToDictionary(
                g => g.Plot,
                g => new UnitPoint((g.Points.Min(p => p.U) + g.Points.Max(p => p.U)) / 2, (g.Points.Min(p => p.V) + g.Points.Max(p => p.V)) / 2),
                StringComparer.Ordinal);
        return new Index(plots, members, middles);
    }

    private static string Key(string path) => path.Replace('\\', '/').ToUpperInvariant();
}
