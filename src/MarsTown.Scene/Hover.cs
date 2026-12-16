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
        var hit = scene.Primitives.Reverse()
            .OfType<PolygonPrimitive>()
            .FirstOrDefault(p => (p.Kind is "building" or "house" or "alien" or "workplace" || (p.Kind == "agent" && Figure(view, p.ObjectId) is not null))
                && Contains(p.Points, point));
        return hit is null ? null : Name(view, hit.ObjectId);
    }

    /// <summary>
    /// A figure at the farm (014 T039) or asleep in its house (005 FR-022): "Wright · branch · worktree"; a sleeper with no
    /// worktree reads "Hodor · asleep"; null for any other figure.
    /// </summary>
    private static string? Figure(ColonyView view, string objectId)
    {
        var parts = objectId.Split(':');
        var agent = parts.Length > 1 ? view.Agents.FirstOrDefault(a => string.Equals(a.Name, parts[1], StringComparison.OrdinalIgnoreCase)) : null;
        var row = agent is null ? null
            : parts.Length > 2 && int.TryParse(parts[2], System.Globalization.CultureInfo.InvariantCulture, out var i) && i < agent.Presence.Count ? agent.Presence[i]
            : agent.Presence.Count == 1 ? agent.Presence[0] : null;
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
    private static bool Contains(IReadOnlyList<Point2> polygon, Point2 p)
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
