namespace MarsTown.Scene;

/// <summary>
/// One scene with every map-object kind this feature draws, each labeled with its kind name, to compare with the
/// approved mockup (FR-012). Kinds drawn by later features are allowed to be missing; any other kind without a
/// drawing is named by <see cref="MissingDrawings"/> and drawn as a gray box with its name.
/// </summary>
public static class SampleSheet
{
    public static IReadOnlySet<string> DrawnKinds { get; } =
        new HashSet<string>(StringComparer.Ordinal) { "building", "house", "agent", "colony-center", "data-core" };

    /// <summary>Kinds the later features draw (data-model.md Map object kinds).</summary>
    public static IReadOnlySet<string> LaterFeatureKinds { get; } =
        new HashSet<string>(StringComparer.Ordinal) { "alien", "trash-item", "greenhouse", "beacon" };

    private static readonly FeatureView[] Features =
    [
        new("001-no-tasks", 1, "No tasks", "Draft", true, "blueprint", 0, 0, true, 0),
        new("002-in-progress", 2, "In progress", "Planned", true, "solid", 4, 6, false, 0.4),
        new("003-done", 3, "Done", "Built", true, "solid", 10, 0, false, 1),
        new("004-stale", 4, "Stale", "Planned", false, "solid", 2, 3, false, 0.4),
    ];

    private static readonly AgentView[] Agents =
    [
        new("Hodor", "house:hodor", "construction-site:002-in-progress"),
        new("Floyd", "house:floyd", "house:floyd"),
    ];

    /// <summary>The kinds in <paramref name="kinds"/> with no drawing here and not left to a later feature.</summary>
    public static IReadOnlyList<string> MissingDrawings(IReadOnlyList<string> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        return [.. kinds.Where(k => !DrawnKinds.Contains(k) && !LaterFeatureKinds.Contains(k)).Distinct(StringComparer.Ordinal)];
    }

    public static Scene Build(IReadOnlyList<string> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        var map = SceneBuilder.Build(ColonyView.Empty with { Features = Features, Agents = Agents }, []);
        var extra = new List<Primitive>();
        ColonyCenter(extra);
        var missing = MissingDrawings(kinds);
        for (var i = 0; i < missing.Count; i++)
        {
            Placeholder(extra, missing[i], new Tile(3 + (3 * i), 11));
        }

        Captions(extra);
        return map with { Primitives = [.. map.Primitives, .. extra] };
    }

    /// <summary>The colony center: a flat paved square beside the data core (the desk on it belongs to feature 006).</summary>
    private static void ColonyCenter(List<Primitive> into)
    {
        var tile = new Tile(0, 8);
        Point2[] square = [Layout.Project(tile.X, tile.Y), Layout.Project(tile.X + 2, tile.Y), Layout.Project(tile.X + 2, tile.Y + 2), Layout.Project(tile.X, tile.Y + 2)];
        into.Add(new PolygonPrimitive("colony-center", "colony-center", "plaza", [.. square], Fill.Solid, Palette.Plaza, Palette.Edge, false));
    }

    private static void Placeholder(List<Primitive> into, string kind, Tile tile)
    {
        Point2[] square = [Layout.Project(tile.X, tile.Y), Layout.Project(tile.X + 1, tile.Y), Layout.Project(tile.X + 1, tile.Y + 1), Layout.Project(tile.X, tile.Y + 1)];
        into.Add(new PolygonPrimitive("unknown:" + kind, kind, "placeholder", [.. square], Fill.Solid, Palette.Placeholder, Palette.Edge, false));
        Caption(into, Below(tile, 1), 0, kind);
    }

    private static void Captions(List<Primitive> into)
    {
        Caption(into, Below(Layout.BuildingTile(0), 2), 0, "building", "building: no tasks");
        Caption(into, Below(Layout.BuildingTile(1), 2), 0, "building: in progress", "cutaway", "agent");
        Caption(into, Below(Layout.BuildingTile(2), 2), 0, "building: done", "progress bar");
        Caption(into, Below(Layout.BuildingTile(3), 2), 0, "stale mark");
        Caption(into, Below(Layout.HouseTile(0), 1), 0, "house");
        Caption(into, Below(Layout.DataCoreTile, 1), 0, "data-core");
        Caption(into, Below(new Tile(0, 8), 2), 0, "colony-center");
    }

    private static Point2 Below(Tile tile, int size) => Layout.Project(tile.X + size, tile.Y + size) with { Y = Layout.Project(tile.X + size, tile.Y + size).Y + 4 };

    private static void Caption(List<Primitive> into, Point2 at, int line, params string[] texts)
    {
        foreach (var text in texts)
        {
            var (width, _) = BitmapFont.Measure(text, 1);
            into.Add(new TextPrimitive("sheet", "sheet", "sheet_caption", text, new Point2(at.X - (width / 2), at.Y + (line * 10)), 1, Palette.Caption));
            line++;
        }
    }
}
