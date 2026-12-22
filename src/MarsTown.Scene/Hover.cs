namespace MarsTown.Scene;

/// <summary>
/// What the mouse is over: the full name of the building or house, an alien's worktree and branch (009), a farm figure
/// (014) or a sleeper (005 US7), for a tooltip (research R7).
/// </summary>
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

    private static PolygonPrimitive? Hit(Scene scene, ColonyView view, Point2 point)
    {
        var primitives = scene.Primitives;
        for (var i = primitives.Count - 1; i >= 0; i--)
        {
            if (primitives[i] is PolygonPrimitive p
                && (p.Kind is "building" or "house" or "alien" or "workplace" || (p.Kind == "agent" && Figure(view, p.ObjectId) is not null))
                && !Shapes.IsLabelPart(p.Part)
                && Inside(p.Points, point))
            {
                return p;
            }
        }

        return null;
    }

    /// <summary>
    /// The id of the topmost object whose body is under <paramref name="point"/> (map pixels), in painter's order; labels
    /// and other hover parts are never targets (US9 sc.4, sc.5, research R12). Null over ground or empty space.
    /// </summary>
    public static string? ObjectAt(Scene scene, Point2 point)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (Beacons.At(scene, point) is string beacon)
        {
            return Beacons.Prefix + beacon;
        }

        var primitives = scene.Primitives;
        for (var i = primitives.Count - 1; i >= 0; i--)
        {
            if (primitives[i] is PolygonPrimitive p
                && Inside(p.Points, point)
                && Targets.Contains(p.Kind)
                && !Shapes.IsLabelPart(p.Part)
                && p.Part != StaleShade
                && !IsHoverPart(scene, p))
            {
                return p.ObjectId;
            }
        }

        return null;
    }

    /// <summary>True when <paramref name="p"/> is one of the scene's hover parts, drawn in by <see cref="Scene.WithHover"/>.</summary>
    private static bool IsHoverPart(Scene scene, PolygonPrimitive p)
    {
        foreach (var label in scene.Labels)
        {
            if (p.Equals(label))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The stale hatch over an object: a shade, never a target, so the farm's plots stay targets under it (008 FR-024).</summary>
    private const string StaleShade = "stale_mark";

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
        if (Beacons.At(scene, point) is string beacon)
        {
            return BeaconDrawing.Tooltip(view, beacon);
        }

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

    /// <summary>
    /// A figure at the farm (014 T039) or asleep in its house (005 FR-022): "Wright · branch · worktree"; a sleeper with no
    /// worktree reads "Hodor · asleep"; an anonymous figure its hover text (017 FR-009); null for any other figure.
    /// </summary>
    private static string? Figure(ColonyView view, string objectId)
    {
        if (AnonymousFigures.Row(view, objectId) is { } anonymous)
        {
            return AnonymousFigures.Text(anonymous);
        }

        var agent = FigureId.Agent(view, objectId);
        var row = agent is null ? null : FigureId.Row(agent, objectId) ?? (agent.Presence.Count == 1 ? agent.Presence[0] : null);
        return row switch
        {
            { WorktreePath: string path } when row.Place == "farm" || row.Animation == "sleeping" => $"{agent!.Name} · {row.Branch ?? "?"} · {path}",
            { Animation: "sleeping" } => agent!.Name + Asleep,
            _ => null,
        };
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

        if (Figure(view, objectId) is string figure)
        {
            return figure;
        }

        const string building = "building:";
        if (objectId.StartsWith(building, StringComparison.Ordinal))
        {
            var feature = view.Features.FirstOrDefault(f => f.Id == objectId[building.Length..]);
            return feature is null ? null : BuildingDrawing.FullLabel(feature) + WorkplaceDrawing.BuildingExtras(view, "construction-site:" + feature.Id);
        }

        return view.Agents.FirstOrDefault(a => a.House == objectId) is { } agent ? HouseText(view, agent) : null;
    }

    private const string Asleep = " · asleep";

    /// <summary>A house reads its agent's name, and "Name · asleep" while a sleeper is inside it (005 FR-022).</summary>
    private static string HouseText(ColonyView view, AgentView agent) =>
        agent.Presence.Any(r => r.Animation == "sleeping") && !Staleness.UnreadableHouses(view).Contains(agent.House!)
            ? agent.Name + Asleep
            : agent.Name;

    /// <summary>Inside or on the edge of a convex polygon, in either winding.</summary>
    public static bool Contains(IReadOnlyList<Point2> polygon, Point2 p)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        return Inside(polygon, p);
    }

    /// <summary><see cref="Contains"/> for any list; generic so a struct list such as a primitive's points is never boxed.</summary>
    internal static bool Inside<TList>(TList polygon, Point2 p)
        where TList : IReadOnlyList<Point2>
    {
        if (polygon.Count < 3)
        {
            return false;
        }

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
