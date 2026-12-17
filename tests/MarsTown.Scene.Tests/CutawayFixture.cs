using System.Security.Cryptography;
using System.Text;

namespace MarsTown.Scene.Tests;

/// <summary>Spec 012 US4 (the real cutaway, FR-021 to FR-023): agents inside roofed bodies and queries on the open drawing.</summary>
internal static class CutawayFixture
{
    public const string Site = "construction-site:001-a";

    /// <summary>Hodor inside the first building by his place.</summary>
    public static AgentView ByPlace => new("Hodor", "house:hodor", Site);

    /// <summary>Hodor inside the first building by a presence row.</summary>
    public static AgentView ByPresence => new("Hodor", "house:hodor", null) { Presence = [new PresenceView("working", "welding", Site, true, null, null)] };

    /// <summary>The parts an open body never draws: the front walls and the roof of every roofed type.</summary>
    public static readonly HashSet<string> FrontParts = new(StringComparer.Ordinal)
    {
        "floor_solid", "floor_tentative", "floor_outline", "roof", "wall", "door", "office_wall", "office_roof",
    };

    /// <summary>The interior colors of FR-023.</summary>
    public static readonly HashSet<Rgba> InteriorColors =
    [
        Palette.InteriorPanelLeft, Palette.InteriorPanelRight, Palette.InteriorEdge, Palette.InteriorBaseboard, Palette.InteriorTrim,
        Palette.InteriorEdge with { A = 0x66 },
    ];

    /// <summary>A short hash of an object's primitives as <see cref="SceneText"/> writes them, for characterization literals.</summary>
    public static string Hash(Scene scene, string objectId) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(SceneText.Serialize(scene with { Primitives = [.. scene.Primitives.Where(p => p.ObjectId == objectId)] }))))[..16].ToLowerInvariant();

    /// <summary>Inside or on the edge of a convex polygon.</summary>
    public static bool Inside(IReadOnlyList<Point2> polygon, Point2 p) => Scenarios.Us6LotTests.Inside(polygon, p);

    /// <summary>The far (back) faces of a footprint: the edges whose midpoint lies above its center, in footprint order.</summary>
    public static List<(Point2 From, Point2 To)> BackFaces(IReadOnlyList<Point2> footprint)
    {
        var centerY = (footprint.Min(p => p.Y) + footprint.Max(p => p.Y)) / 2;
        return [.. Enumerable.Range(0, footprint.Count)
            .Select(i => (From: footprint[i], To: footprint[(i + 1) % footprint.Count]))
            .Where(e => e.From.Y + e.To.Y < 2 * centerY)];
    }

    /// <summary>The wall polygon on the face from <paramref name="a"/> to <paramref name="b"/>, from <paramref name="bottom"/> up <paramref name="height"/> pixels, as Shapes.Walls winds it.</summary>
    public static Point2[] Face(Point2 a, Point2 b, int bottom, int height) =>
        [a with { Y = a.Y - bottom }, b with { Y = b.Y - bottom }, b with { Y = b.Y - bottom - height }, a with { Y = a.Y - bottom - height }];

    public static List<PolygonPrimitive> Polygons(Scene scene, string objectId, string part) =>
        [.. scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == objectId && p.Part == part)];

    public static List<string> Parts(Scene scene, string objectId) => [.. scene.Primitives.Where(p => p.ObjectId == objectId).Select(p => p.Part)];
}
