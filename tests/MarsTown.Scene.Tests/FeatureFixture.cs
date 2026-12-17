namespace MarsTown.Scene.Tests;

/// <summary>Feature 012: one-feature colonies and part queries for the building visuals scenarios.</summary>
internal static class FeatureFixture
{
    public const string Id = "building:001-a";

    /// <summary>A feature with the given stage, status and counts; without tasks it is at placeholder height.</summary>
    public static FeatureView Feature(string? stage, string? status, int done, int remaining, int? tentative = null, string id = "001-a", int number = 1) =>
        new(id, number, "A", status, true, stage, done, remaining, done + remaining == 0, done + remaining == 0 ? 0 : (double)done / (done + remaining))
        {
            TasksTentativeDone = tentative,
        };

    public static ColonyView One(string? stage, string? status, int done, int remaining, int? tentative = null, params AgentView[] agents) =>
        ColonyView.Empty with { Features = [Feature(stage, status, done, remaining, tentative)], Agents = agents };

    public static Scene Build(string? stage, string? status, int done, int remaining, int? tentative = null, params AgentView[] agents) =>
        SceneBuilder.Build(One(stage, status, done, remaining, tentative, agents), []);

    public static List<Primitive> Of(Scene scene, string objectId = Id) =>
        scene.Primitives.Where(p => p.ObjectId == objectId).ToList();

    public static List<PolygonPrimitive> Polygons(Scene scene, string part, string objectId = Id) =>
        scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == objectId && p.Part == part).ToList();

    public static List<LinePrimitive> Lines(Scene scene, string part, string objectId = Id) =>
        scene.Primitives.OfType<LinePrimitive>().Where(p => p.ObjectId == objectId && p.Part == part).ToList();

    public static List<string> Parts(Scene scene, string objectId = Id) =>
        Of(scene, objectId).Select(p => p.Part).ToList();

    /// <summary>The four screen corners (top, right, bottom, left) of the first building's 2-tile footprint raised by <paramref name="lift"/> pixels.</summary>
    public static Point2[] Diamond(int lift)
    {
        var t = Layout.BuildingTile(0);
        Point2 Up(Point2 p) => p with { Y = p.Y - lift };
        return [Up(Layout.Project(t.X, t.Y)), Up(Layout.Project(t.X + 2, t.Y)), Up(Layout.Project(t.X + 2, t.Y + 2)), Up(Layout.Project(t.X, t.Y + 2))];
    }

    /// <summary>
    /// The first building's body (012 US6): its 2-tile lot diamond raised by <paramref name="lift"/> and moved in by 1/4 tile,
    /// 16 px along x at the left and right corners and 8 px along y at the top and bottom corners.
    /// </summary>
    public static Point2[] Body(int lift)
    {
        var d = Diamond(lift);
        return [d[0] with { Y = d[0].Y + 8 }, d[1] with { X = d[1].X - 16 }, d[2] with { Y = d[2].Y - 8 }, d[3] with { X = d[3].X + 16 }];
    }

    /// <summary>The height in pixels of a part's first polygon, its left wall; 0 when the part is absent.</summary>
    public static int WallHeight(Scene scene, string part)
    {
        var walls = Polygons(scene, part);
        return walls.Count == 0 ? 0 : walls[0].Points[0].Y - walls[0].Points[3].Y;
    }

    /// <summary>Floors of a part (4 px each).</summary>
    public static int FloorsOf(Scene scene, string part) => WallHeight(scene, part) / SceneBuilder.FloorHeight;

    /// <summary>The object's primitives without colors, positions and its label: type, part, fill, dash and non-label text.</summary>
    public static string Signature(Scene scene, string objectId = Id) => SignatureOf(scene, objectId, p => p.Part != "label");

    /// <summary>As <see cref="Signature"/>, without the label box and progress bar, so only the building itself is compared.</summary>
    public static string BodySignature(Scene scene, string objectId = Id) =>
        SignatureOf(scene, objectId, p => !p.Part.StartsWith("label", StringComparison.Ordinal) && !p.Part.StartsWith("progress", StringComparison.Ordinal));

    private static string SignatureOf(Scene scene, string objectId, Func<Primitive, bool> keep) => string.Join(
        ';',
        scene.Primitives.Where(p => p.ObjectId == objectId && keep(p)).Select(p => p switch
        {
            PolygonPrimitive polygon => $"polygon {polygon.Part} {polygon.Fill} {polygon.Dashed}",
            LinePrimitive line => $"line {line.Part} {line.Dashed} {line.Faint}",
            TextPrimitive text => $"text {text.Part} {text.Text}",
            _ => p.Part,
        }));
}
