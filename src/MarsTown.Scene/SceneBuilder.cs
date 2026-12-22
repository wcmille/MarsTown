namespace MarsTown.Scene;

/// <summary>Builds the scene for one colony state; a pure function of its input (FR-001, FR-014).</summary>
public static class SceneBuilder
{
    public const int Width = 1280;
    public const int Height = 720;
    public const int FloorHeight = Layout.FloorHeight;
    public const int PlaceholderFloors = BuildingDrawing.PlaceholderFloors;
    public const int FloorCap = BuildingDrawing.FloorCap;
    public const int MaxLabelChars = BuildingDrawing.MaxLabelChars;
    public const int ProgressBarWidth = BuildingDrawing.ProgressBarWidth;
    public const string AlienAttackSite = AlienDrawing.AttackSite;
    public const string SleepingTag = PresenceDrawing.SleepingTag;
    public const string WalkingTag = PresenceDrawing.WalkingTag;
    public const string WeldingTag = PresenceDrawing.WeldingTag;
    public const string WaitingTag = PresenceDrawing.WaitingTag;
    public const int WalkFrames = PresenceDrawing.WalkFrames;

    /// <summary>The widest an anonymous figure's hover text is drawn, in pixels; longer text is cut by <see cref="TextFit"/> (017 FR-009).</summary>
    public const int AnonymousLabelWidth = 480;
    public const string FarmTitle = FarmDrawing.Title;
    public const string EmptyColonyBanner = ColonyView.EmptyColonyText;

    private const int CorePlinthHeight = 8;
    private const int CoreHeight = 30;
    private const int TickerVisibleLines = 4;
    private const int TickerLineHeight = 14;

    /// <summary>The height of the ticker strip at the bottom; the map area is the scene above it.</summary>
    public const int TickerStripHeight = (TickerLineHeight * TickerVisibleLines) + 12;

    /// <summary>The scene with the ticker lines the view gives (warnings, empty colony) and no events.</summary>
    public static Scene Build(ColonyView view) => Build(view, Ticker.Compose(view ?? throw new ArgumentNullException(nameof(view)), []));

    /// <summary>The scene with the given ticker lines in the strip at the bottom.</summary>
    public static Scene Build(ColonyView view, IReadOnlyList<TickerLine> ticker) => Build(view, ticker, null);

    /// <summary>The scene at <paramref name="size"/>: the world as at the default size, the background, banner and ticker strip fitted to the edges (US11).</summary>
    public static Scene Build(ColonyView view, IReadOnlyList<TickerLine> ticker, SceneSize size) =>
        Build(view, ticker, null, Sprites.EmptySpriteSet.Instance, size);

    /// <summary>
    /// The farm's size in tiles for <paramref name="view"/>: as wide as its buildings in a line need and as deep as its
    /// building rows (008 FR-018, FR-022), so the treemap is laid out in the farm's own shape (FR-020).
    /// </summary>
    public static (int Width, int Depth) FarmTiles(ColonyView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var frame = new MapFrame(Layout.BuildingsPerRow(Housed(view).Count));
        return (frame.FarmWidth, frame.FarmDepth(view.Features.Count));
    }

    /// <summary>The agents with a house drawn on the map.</summary>
    private static List<AgentView> Housed(ColonyView view) => [.. view.Agents.Where(a => a.House is not null && !MapPlaces.NoHouse.Contains(a.Name))];

    /// <summary>The scene with the ticker lines and, when given, feature 8's farm on its tiles (<see cref="Layout.FarmTile"/>).</summary>
    public static Scene Build(ColonyView view, IReadOnlyList<TickerLine> ticker, FarmLayer? farm) =>
        Build(view, ticker, farm, Sprites.EmptySpriteSet.Instance);

    /// <summary>The scene with the given sprites in place of the parts they cover (012 US5); a part without a sprite stays shapes.</summary>
    public static Scene Build(ColonyView view, IReadOnlyList<TickerLine> ticker, FarmLayer? farm, Sprites.ISpriteSet sprites) =>
        Build(view, ticker, farm, sprites, SceneSize.Default);

    /// <summary>The scene at <paramref name="size"/>, with the farm and sprites as given (US11).</summary>
    public static Scene Build(ColonyView view, IReadOnlyList<TickerLine> ticker, FarmLayer? farm, Sprites.ISpriteSet sprites, SceneSize size) =>
        Build(view, ticker, farm, sprites, size, Menu.SceneOptions.None);

    /// <summary>
    /// As the other overloads, with what the caller asks for in <paramref name="options"/> (016 FR-025, D12): with no
    /// project menu the scene is exactly as before; with one, the menu button, the ticker shifted by its width and, when
    /// the menu is open, the backdrop and the dialog as the topmost primitives.
    /// </summary>
    public static Scene Build(ColonyView view, IReadOnlyList<TickerLine> ticker, FarmLayer? farm, Sprites.ISpriteSet sprites, SceneSize size, Menu.SceneOptions options) =>
        new SceneCache().Build(view, ticker, farm, sprites, size, options);

    /// <summary>The parts of the map that do not depend on the time the scene is drawn at: all but the presence figures.</summary>
    internal sealed record World(
        MapFrame Frame,
        List<AgentView> Housed,
        AgentSpots Spots,
        IReadOnlySet<string> Unreadable,
        IReadOnlyList<MapObject> Objects,
        MapObject? Field,
        (List<Primitive> Items, List<Primitive> Labels) Beacons,
        string? Banner);

    /// <summary>The map of <paramref name="view"/> in view <paramref name="turn"/>, without the presence figures.</summary>
    internal static World WorldOf(ColonyView view, FarmLayer? farm, Sprites.ISpriteSet sprites, int turn)
    {
        var housed = Housed(view);
        var features = MapPlaces.FeatureIndex(view);
        var frame = new MapFrame(Layout.BuildingsPerRow(housed.Count), turn & 7);
        if (frame.View != 0)
        {
            sprites = Sprites.EmptySpriteSet.Instance; // Sprites are drawn for one view (012 US5).
        }

        var places = AgentDrawing.AgentPlaces(view, housed, features);
        var spots = AgentSpots.Of(view, frame, housed, features, places, farm);
        var agentsStale = Staleness.AgentsStale(view);
        var objects = new List<MapObject> { ColonyCenterDrawing.Center(view, frame), DataCore(frame) };
        var unreadable = Staleness.UnreadableHouses(view);
        objects.AddRange(AgentDrawing.Houses(frame, housed, agentsStale, unreadable, PresenceDrawing.Sleepers(housed, unreadable)));
        objects.AddRange(BuildingDrawing.Buildings(view, frame, [.. places.Select(p => p.Building).OfType<int>(), .. PresenceDrawing.Occupied(view, features)], sprites));
        objects.AddRange(AlienDrawing.Sites(view, frame));
        objects.AddRange(WorkplaceDrawing.Drawn(view, frame));
        objects.AddRange(places.Select(p => AgentDrawing.AgentFigure(frame, view.Agents[p.AgentIndex], p.AgentIndex, spots.Unreported(p.AgentIndex))));
        FigureLabels.Add(objects, view);
        var banner = view.Refusal ?? (view.IsEmptyColony ? EmptyColonyBanner : null);
        var field = farm is null ? null : FarmDrawing.Field(farm, frame, view.Features.Count);
        return new World(frame, housed, spots, unreadable, objects, field, BeaconDrawing.Draw(view, frame), banner);
    }

    /// <summary>The scene of <paramref name="world"/> with the presence figures at <see cref="Menu.SceneOptions.At"/>, the ground under all, and the strip, controls and menu.</summary>
    internal static Scene Compose(World world, ColonyView view, IReadOnlyList<TickerLine> ticker, SceneSize size, Menu.SceneOptions options)
    {
        var (frame, field, beacons, banner) = (world.Frame, world.Field, world.Beacons, world.Banner);
        var figures = PresenceDrawing.Figures(view, frame, world.Housed, world.Spots, world.Unreadable, options.At).ToList();
        FigureLabels.Add(figures, view);
        var ordered = DrawOrder(frame, [.. world.Objects, .. figures]);
        List<Primitive> primitives =
        [
            .. Background(size),
            .. Ground(frame, field is null ? ordered : [.. ordered, field]),
            .. field?.Body.Items ?? [],
            .. ordered.SelectMany(o => o.Body.Items),
            .. ordered.SelectMany(o => o.Overlay.Items),
            .. field?.Overlay.Items ?? [],
            .. beacons.Items,
            .. Banner(banner, size.Width),
            .. TickerStrip(ticker, size, options.ProjectMenu is null ? 0 : Menu.MenuLayout.ButtonSide, options.Sound is null ? 0 : SoundControl.Width),
            .. options.Sound is { } sound ? SoundControl.Draw(sound, size, hover: false) : [],
            .. options.RotateButtons ? RotateButtons.Draw(size, 0) : [],
            .. MenuParts(options.ProjectMenu, size),
        ];
        List<MapObject> all = field is null ? ordered : [.. ordered, field];
        return new Scene(size.Width, size.Height, [.. primitives], banner) { Labels = [.. all.SelectMany(o => o.Body.Labels.Concat(o.Overlay.Labels)), .. beacons.Labels] };
    }

    /// <summary>True while a figure of <paramref name="view"/> has a walk that ends after <paramref name="time"/> (005 FR-024).</summary>
    public static bool WalksAfter(ColonyView view, DateTimeOffset time)
    {
        ArgumentNullException.ThrowIfNull(view);
        return PresenceDrawing.WalksAfter(view, time);
    }

    /// <summary>
    /// Solid and outline floors (FR-003): one floor per task up to the cap; above it the solid part is
    /// cap x done / total, rounded down, at least 1 once a task is done and at most 29 until all are (docs/mockups/README.md,
    /// 012 US2). A feature without tasks has neither.
    /// </summary>
    public static (int Solid, int Outline) Floors(int done, int remaining) => BuildingDrawing.Floors(done, remaining);

    /// <summary>A building's label without shortening, as the hover tooltip shows it.</summary>
    public static string FullLabel(FeatureView feature) => BuildingDrawing.FullLabel(feature);

    /// <summary>Where the shape of <paramref name="slot"/> (0 to 11) stands at site <paramref name="siteIndex"/>: its feet.</summary>
    public static Point2 AlienSlotSpot(int siteIndex, int slot) => AlienDrawing.SlotSpot(MapFrame.Default, siteIndex, slot);

    /// <summary>Where Floyd stands at site <paramref name="siteIndex"/>: in front of the aliens, on the site.</summary>
    public static Point2 AlienFloydSpot(int siteIndex) => AlienDrawing.FloydSpot(MapFrame.Default, siteIndex);

    private static MapObject DataCore(MapFrame frame)
    {
        var o = new MapObject(frame, "data-core", "data-core", Layout.DataCoreTile, 1);
        var colors = new BoxColors(Palette.CoreTop, Palette.CoreLeft, Palette.CoreRight, Palette.Edge);
        o.Body.Walls("plinth", o.Ground, 0, CorePlinthHeight, colors, Fill.Solid);
        o.Body.Top("plinth", o.Ground, CorePlinthHeight, colors, Fill.Solid);

        var top = frame.Center(o.Tile, 1);
        var baseCenter = top with { Y = top.Y - CorePlinthHeight };
        var lidCenter = new Point2(baseCenter.X, baseCenter.Y - CoreHeight);
        const int rx = 18, ry = 9;
        var lower = Shapes.Ellipse(baseCenter, rx, ry).Where(p => p.Y >= baseCenter.Y).OrderBy(p => p.X).ToList();
        Point2[] body = [new(lidCenter.X - rx, lidCenter.Y), .. lower, new(lidCenter.X + rx, lidCenter.Y)];
        o.Body.Polygon("core", body, Fill.Solid, Palette.CoreBody, Palette.CoreLid);
        o.Body.Polygon("core_lid", Shapes.Ellipse(lidCenter, rx, ry), Fill.Solid, Palette.CoreLid, Palette.CoreGlow);
        o.Body.Polygon("core_glow", Shapes.Ellipse(lidCenter, 8, 4), Fill.Solid, Palette.CoreGlow, Palette.CoreGlow);
        o.Overlay.Label("Watney · data core", top.X, lidCenter.Y - ry - Shapes.LabelGap + 6, Palette.CoreLid, Palette.CoreLabel);
        return o;
    }

    /// <summary>A line of text across the top of the map for an empty or refused colony; at scale 1 when scale 2 would not fit the window.</summary>
    private static IEnumerable<Primitive> Banner(string? text, int sceneWidth)
    {
        if (text is null)
        {
            return [];
        }

        var s = new Shapes("banner", "banner");
        var scale = BitmapFont.Measure(text, 2).Width + 20 > sceneWidth ? 1 : 2;
        var (width, height) = BitmapFont.Measure(text, scale);
        var left = (sceneWidth - width) / 2;
        s.Polygon("banner_box", Shapes.Rect(left - 10, 16, width + 20, height + 12), Fill.Solid, Palette.LabelBox, Palette.LabelBorder);
        s.Text("banner", text, new Point2(left, 22), scale, Palette.LabelText);
        return s.Items;
    }

    /// <summary>
    /// The newest ticker lines along the bottom, oldest first; the source is drawn as a word (FR-011, FR-016). The text
    /// stops <paramref name="right"/> pixels from the right edge, before the sound control (015 D5).
    /// </summary>
    private static IEnumerable<Primitive> TickerStrip(IReadOnlyList<TickerLine> lines, SceneSize size, int left, int right)
    {
        if (lines.Count == 0)
        {
            return [];
        }

        var s = new Shapes("ticker", "ticker");
        var shown = lines.TakeLast(TickerVisibleLines).ToList();
        var top = size.Height - TickerStripHeight;
        s.Polygon("ticker_strip", Shapes.Rect(left, top, size.Width - left, size.Height - top), Fill.Solid, Palette.TickerStrip, Palette.LabelBorder);
        for (var i = 0; i < shown.Count; i++)
        {
            var y = top + 8 + (i * TickerLineHeight);
            var source = shown[i].Source.ToUpperInvariant();
            s.Text("ticker_source", source, new Point2(left + 16, y), 1, shown[i].FromWatney || shown[i].Source == Ticker.Watney ? Palette.CoreLid : Palette.PercentText);
            var x = left + 16 + BitmapFont.Measure(source, 1).Width + 12;
            // A ticker line never wraps (US11): it is cut to the strip's width.
            s.Text("ticker_text", TextFit.Fit(shown[i].Text, size.Width - right - x - 4), new Point2(x, y), 1, Palette.LabelText);
        }

        return s.Items;
    }

    /// <summary>The menu button and, when the menu is open, the backdrop and the dialog: drawn last, on top (016 FR-024, FR-025).</summary>
    private static IEnumerable<Primitive> MenuParts(Menu.MenuState? menu, SceneSize size) =>
        menu is null ? [] : [.. Menu.MenuButtonDrawing.Draw(menu, size), .. Menu.MenuDialogDrawing.Draw(menu, size)];

    /// <summary>
    /// The order the objects are drawn in, each over those behind it. View 0 sorts by the near side of the footprint; a
    /// turned view takes, again and again, the farthest object that no other left stands behind.
    /// </summary>
    private static List<MapObject> DrawOrder(MapFrame frame, List<MapObject> objects)
    {
        var sorted = objects.OrderBy(o => o.Depth).ThenBy(o => o.Tile.X).ThenBy(o => o.Rank).ThenBy(o => o.Front).ToList();
        if (frame.View == 0)
        {
            return sorted;
        }

        static (Tile, int, int) Footprint(MapObject o) => (o.Tile, o.Size, o.SizeY);
        bool Before(MapObject a, MapObject b) => frame.Behind(Footprint(a), Footprint(b)) && !frame.Behind(Footprint(b), Footprint(a));
        return DrawOrdering.FarthestFirst(sorted, Before);
    }

    private static IEnumerable<Primitive> Ground(MapFrame frame, IReadOnlyList<MapObject> objects)
    {
        var minX = Math.Min(-2, objects.Min(o => o.Tile.X) - 1);
        var minY = Math.Min(1, objects.Min(o => o.Tile.Y) - 2);
        var maxX = objects.Max(o => o.Tile.X + o.Size) + 2;
        var maxY = Math.Max(10, objects.Max(o => o.Tile.Y + o.SizeY) + 2);
        var ground = new Shapes("ground", "ground");
        Point2 P(int x, int y) => frame.Project(x, y);
        Point2 Down(Point2 p) => p with { Y = p.Y + 12 };
        Point2[] corners = [P(minX, minY), P(maxX, minY), P(maxX, maxY), P(minX, maxY)];
        var middle = corners.Min(p => p.X) + corners.Max(p => p.X);
        foreach (var (a, b) in Shapes.FrontFaces(corners))
        {
            ground.Polygon("ground_edge", [a, b, Down(b), Down(a)], Fill.Solid, a.X + b.X <= middle ? Palette.GroundLeft : Palette.GroundRight, Palette.Edge);
        }

        ground.Polygon("ground", corners, Fill.Solid, Palette.GroundTop, Palette.Edge);
        for (var x = minX + 1; x < maxX; x++)
        {
            ground.Line("grid", P(x, minY), P(x, maxY), Palette.GroundGrid);
        }

        for (var y = minY + 1; y < maxY; y++)
        {
            ground.Line("grid", P(minX, y), P(maxX, y), Palette.GroundGrid);
        }

        return ground.Items;
    }

    private static IEnumerable<Primitive> Background(SceneSize size)
    {
        var background = new Shapes("background", "background");
        background.Polygon("background", [new(0, 0), new(size.Width, 0), new(size.Width, size.Height), new(0, size.Height)], Fill.Solid, Palette.Background, Palette.Background);
        return background.Items;
    }
}
