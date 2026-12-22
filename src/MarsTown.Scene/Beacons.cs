using System.Runtime.CompilerServices;

namespace MarsTown.Scene;

/// <summary>
/// The beacons on the map (006 US6, FR-015 to FR-020, beacons.png, style guide beacons.md): one shape per kind with
/// the exact count inside, floating over the place it belongs to, drawn last. This class has the hit test, focus ring
/// and click rule the game uses; <see cref="BeaconLook"/> has each kind's name, color and shape.
/// </summary>
public static class Beacons
{
    /// <summary>Pixels between the centers of two beacons in a row (G6).</summary>
    public const int Pitch = 42;

    /// <summary>A beacon's hit area reaches this many pixels beyond its shape (FR-017).</summary>
    public const int HitMargin = 6;

    /// <summary>A press and release farther apart than this is a pan, never a click (FR-017).</summary>
    public const int ClickSlop = 4;

    /// <summary>Half the height of a beacon; its width grows with a long count.</summary>
    public const int Radius = 14;

    internal const string Kind = "beacon";
    internal const string Prefix = "beacon:";
    internal const string ShapePart = "beacon";

    /// <summary>The kind of the topmost beacon whose hit area (its shape plus <see cref="HitMargin"/>) holds <paramref name="point"/>; null for none.</summary>
    public static string? At(Scene scene, Point2 point)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var primitives = scene.Primitives;
        for (var i = primitives.Count - 1; i >= 0; i--)
        {
            if (primitives[i] is PolygonPrimitive { Kind: Kind, Part: ShapePart } p && Near(p.Points, point))
            {
                return p.ObjectId[Prefix.Length..];
            }
        }

        return null;
    }

    /// <summary>The kinds drawn, in drawing order (the order B steps through).</summary>
    public static IReadOnlyList<string> Kinds(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return [.. scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Kind == Kind && p.Part == ShapePart).Select(p => p.ObjectId[Prefix.Length..])];
    }

    /// <summary>The scene with a dashed ring around the beacon of <paramref name="kind"/> (FR-020, not color alone); unchanged when it is not drawn.</summary>
    /// <remarks>Asking again for the same kind on the same scene gives the same instance, so a frame copies nothing.</remarks>
    public static Scene WithFocus(Scene scene, string? kind)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (kind is null)
        {
            return scene;
        }

        var last = Focused.GetValue(scene, static _ => new StrongBox<FocusResult?>());
        if (last.Value is { } cached && cached.Kind == kind)
        {
            return cached.Scene;
        }

        var focused = Focus(scene, kind);
        last.Value = new FocusResult(kind, focused);
        return focused;
    }

    /// <summary>The last focused scene of each scene, kept beside it so value equality never sees it.</summary>
    private static readonly ConditionalWeakTable<Scene, StrongBox<FocusResult?>> Focused = [];

    private sealed record FocusResult(string Kind, Scene Scene);

    private static Scene Focus(Scene scene, string kind)
    {
        var shape = scene.Primitives.OfType<PolygonPrimitive>().FirstOrDefault(p => p.Kind == Kind && p.Part == ShapePart && p.ObjectId == Prefix + kind);
        if (shape is null)
        {
            return scene;
        }

        const int gap = 5;
        var (left, top) = (shape.Points.Min(p => p.X) - gap, shape.Points.Min(p => p.Y) - gap);
        var ring = Shapes.Rect(left, top, shape.Points.Max(p => p.X) + gap - left, shape.Points.Max(p => p.Y) + gap - top);
        return scene with { Primitives = [.. scene.Primitives, new PolygonPrimitive(shape.ObjectId, Kind, "beacon_focus", [.. ring], Fill.Outline, Palette.LabelText, Palette.LabelText, true)] };
    }

    /// <summary>True when a press and its release are at most <see cref="ClickSlop"/> pixels apart.</summary>
    public static bool IsClick(Point2 press, Point2 release)
    {
        var (dx, dy) = ((long)release.X - press.X, (long)release.Y - press.Y);
        return (dx * dx) + (dy * dy) <= ClickSlop * ClickSlop;
    }

    /// <summary>Inside the convex polygon, or within <see cref="HitMargin"/> pixels of one of its edges.</summary>
    private static bool Near(EquatableArray<Point2> polygon, Point2 p)
    {
        if (Hover.Inside(polygon, p))
        {
            return true;
        }

        for (var i = 0; i < polygon.Count; i++)
        {
            if (Distance(polygon[i], polygon[(i + 1) % polygon.Count], p) <= HitMargin)
            {
                return true;
            }
        }

        return false;
    }

    private static double Distance(Point2 a, Point2 b, Point2 p)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        var length = (dx * dx) + (dy * dy);
        var t = length == 0 ? 0 : Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / length, 0, 1);
        var (x, y) = (a.X + (t * dx) - p.X, a.Y + (t * dy) - p.Y);
        return Math.Sqrt((x * x) + (y * y));
    }
}
