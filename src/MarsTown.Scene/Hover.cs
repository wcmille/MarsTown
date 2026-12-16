namespace MarsTown.Scene;

/// <summary>What the mouse is over: the full name of the building or house, or an alien's worktree and branch (009), for a tooltip (research R7).</summary>
public static class Hover
{
    /// <summary>The full name of the topmost building or house drawn under <paramref name="point"/> (map pixels), or null.</summary>
    public static string? At(Scene scene, ColonyView view, Point2 point)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(view);
        var hit = Hit(scene, view, point);
        return hit is null ? null : Name(view, hit.ObjectId);
    }

    private static PolygonPrimitive? Hit(Scene scene, ColonyView view, Point2 point) =>
        scene.Primitives.Reverse()
            .OfType<PolygonPrimitive>()
            .FirstOrDefault(p => (p.Kind is "building" or "house" or "alien" or "workplace" || (p.Kind == "agent" && FarmFigure(view, p.ObjectId) is not null))
                && !Shapes.IsLabelPart(p.Part)
                && Contains(p.Points, point));

    /// <summary>
    /// The id of the topmost object whose body is under <paramref name="point"/> (map pixels), in painter's order; labels
    /// and other hover parts are never targets (US9 sc.4, sc.5, research R12). Null over ground or empty space.
    /// </summary>
    public static string? ObjectAt(Scene scene, Point2 point)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var hoverParts = scene.Labels.ToHashSet();
        return scene.Primitives.Reverse()
            .OfType<PolygonPrimitive>()
            .FirstOrDefault(p => Targets.Contains(p.Kind) && !Shapes.IsLabelPart(p.Part) && !hoverParts.Contains(p) && Contains(p.Points, point))
            ?.ObjectId;
    }

    /// <summary>The kinds whose bodies are hover targets (data-model.md, amendment).</summary>
    private static readonly HashSet<string> Targets = new(StringComparer.Ordinal) { "building", "house", "agent", "data-core", "colony-center", "farm", "workplace", "alien" };

    /// <summary>
    /// The tooltip chip under <paramref name="point"/>: only detail beyond the object's label, never the label again
    /// (FR-023, D1); null when there is none.
    /// </summary>
    public static string? Chip(Scene scene, ColonyView view, Point2 point)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(view);
        var hit = Hit(scene, view, point);
        if (hit is null || Name(view, hit.ObjectId) is not string text)
        {
            return null;
        }

        var label = scene.Labels.OfType<TextPrimitive>().FirstOrDefault(t => t.ObjectId == hit.ObjectId && t.Part == "label")?.Text;
        if (label is null || !text.StartsWith(label, StringComparison.Ordinal))
        {
            return text;
        }

        var rest = text[label.Length..].TrimStart(' ', '·');
        return rest.Length == 0 ? null : rest;
    }

    /// <summary>A figure at the farm (014 T039): "Wright · branch · worktree"; null for any other figure.</summary>
    private static string? FarmFigure(ColonyView view, string objectId)
    {
        var parts = objectId.Split(':');
        var agent = parts.Length > 1 ? view.Agents.FirstOrDefault(a => string.Equals(a.Name, parts[1], StringComparison.OrdinalIgnoreCase)) : null;
        var row = agent is null ? null
            : parts.Length > 2 && int.TryParse(parts[2], System.Globalization.CultureInfo.InvariantCulture, out var i) && i < agent.Presence.Count ? agent.Presence[i]
            : agent.Presence.Count == 1 ? agent.Presence[0] : null;
        return row is { Place: "farm", WorktreePath: string path }
            ? $"{agent!.Name} · {row.Branch ?? "?"} · {path}"
            : null;
    }

    private static string? Name(ColonyView view, string objectId)
    {
        if (AlienDrawing.Tooltip(view, objectId) is string alien)
        {
            return alien;
        }

        if (WorkplaceDrawing.Tooltip(view, objectId) is string office)
        {
            return office;
        }

        if (FarmFigure(view, objectId) is string figure)
        {
            return figure;
        }

        const string building = "building:";
        if (objectId.StartsWith(building, StringComparison.Ordinal))
        {
            var feature = view.Features.FirstOrDefault(f => f.Id == objectId[building.Length..]);
            return feature is null ? null : BuildingDrawing.FullLabel(feature) + WorkplaceDrawing.BuildingExtras(view, "construction-site:" + feature.Id);
        }

        return view.Agents.FirstOrDefault(a => a.House == objectId)?.Name;
    }

    /// <summary>Inside or on the edge of a convex polygon, in either winding.</summary>
    internal static bool Contains(IReadOnlyList<Point2> polygon, Point2 p)
    {
        bool positive = false, negative = false;
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            var cross = ((long)(b.X - a.X) * (p.Y - a.Y)) - ((long)(b.Y - a.Y) * (p.X - a.X));
            positive |= cross > 0;
            negative |= cross < 0;
        }

        return !(positive && negative);
    }
}
