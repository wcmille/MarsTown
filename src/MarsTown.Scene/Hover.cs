namespace MarsTown.Scene;

/// <summary>What the mouse is over: the full name of the building or house, for a tooltip (research R7).</summary>
public static class Hover
{
    /// <summary>The full name of the topmost building or house drawn under <paramref name="point"/> (map pixels), or null.</summary>
    public static string? At(Scene scene, ColonyView view, Point2 point)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(view);
        var hit = scene.Primitives.Reverse()
            .OfType<PolygonPrimitive>()
            .FirstOrDefault(p => p.Kind is "building" or "house" && Contains(p.Points, point));
        return hit is null ? null : Name(view, hit.ObjectId);
    }

    private static string? Name(ColonyView view, string objectId)
    {
        const string building = "building:";
        if (objectId.StartsWith(building, StringComparison.Ordinal))
        {
            var feature = view.Features.FirstOrDefault(f => f.Id == objectId[building.Length..]);
            return feature is null ? null : SceneBuilder.FullLabel(feature);
        }

        const string unreadable = "house:unreadable:";
        if (objectId.StartsWith(unreadable, StringComparison.Ordinal))
        {
            return "unreadable: " + objectId[unreadable.Length..];
        }

        return view.Agents.FirstOrDefault(a => a.House == objectId)?.Name;
    }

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
