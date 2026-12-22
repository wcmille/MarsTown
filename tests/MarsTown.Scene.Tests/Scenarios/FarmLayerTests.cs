namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Feature 8's farm drawn on the map: the scene's one input for it (008 T016).</summary>
public class FarmLayerTests
{
    private static readonly Rgba Green = new(46, 125, 50);
    private static readonly Rgba Light = new(200, 240, 160);

    private const string Plot = "farm-plot:src/A.cs";

    /// <summary>One plot, src/A.cs, over the whole farm (008 FR-024: its marks carry the plot).</summary>
    private static FarmLayer Farm(string? label = null) => new(label, [
        new FarmMark(FarmMarkKind.Pane, [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], Green) { Plot = "src/A.cs" },
        new FarmMark(FarmMarkKind.Label, [new(0.5, 0.5)], Light, "A.cs") { Plot = "src/A.cs" },
        new FarmMark(FarmMarkKind.Line, [new(0.25, 0.5), new(0.25, 0.25)], Light) { Plot = "src/A.cs" },
        new FarmMark(FarmMarkKind.Triangle, [new(0, 1), new(1, 1), new(0.5, 0.5)], Light) { Plot = "src/A.cs" },
    ]);

    private static Scene Build(FarmLayer? farm) =>
        SceneBuilder.Build(ColonyReader.Read(Fixture.Text("three-specs.json")), [], farm);

    /// <summary>The farm's primitives and its plots' (008 FR-024: a plot is an object of kind farm).</summary>
    private static List<Primitive> FarmItems(Scene scene) => [.. scene.Primitives.Where(p => p.Kind == "farm")];

    private static Point2 At(double u, double v)
    {
        var tile = Layout.FarmTile;
        var x = tile.X + (u * Layout.FarmWidth);
        var y = tile.Y + (v * Layout.FarmDepth(3)); // three-specs.json: 3 buildings
        return new Point2(
            (int)Math.Round(Layout.OriginX + ((x - y) * Layout.TileWidth / 2), MidpointRounding.AwayFromZero),
            (int)Math.Round(Layout.OriginY + ((x + y) * Layout.TileHeight / 2), MidpointRounding.AwayFromZero));
    }

    [Fact]
    public void The_farm_stands_up_and_left_of_the_first_building_column()
    {
        var farmTop = At(0, 0);
        var farmRight = At(1, 0);
        var farmBottom = At(1, 1);
        var building = Layout.Project(Layout.BuildingTile(0).X, Layout.BuildingTile(0).Y);

        Assert.True((farmTop.X + farmBottom.X) / 2 < building.X, $"farm center x {(farmTop.X + farmBottom.X) / 2} is not left of {building.X}");
        Assert.True((farmTop.Y + farmBottom.Y) / 2 < building.Y, $"farm center y {(farmTop.Y + farmBottom.Y) / 2} is not above {building.Y}");
        Assert.True(farmRight.X < building.X, "the farm's right corner is not left of the first building");
    }

    [Fact]
    public void The_farm_tiles_never_overlap_the_data_core_buildings_or_houses()
    {
        var farm = Layout.FarmTile;
        bool Overlaps(Tile tile, int size) =>
            tile.X < farm.X + Layout.FarmWidth && farm.X < tile.X + size && tile.Y < farm.Y + Layout.FarmDepth(40) && farm.Y < tile.Y + size;

        Assert.False(Overlaps(Layout.DataCoreTile, 1));
        Assert.True(farm.Y > Layout.HouseRowY + 1, "the farm stays clear of the house row and its agents");
        for (var i = 0; i < 40; i++)
        {
            Assert.False(Overlaps(Layout.BuildingTile(i), Layout.BuildingPitch), $"building {i}");
            Assert.False(Overlaps(Layout.HouseTile(i), 2), $"house {i} and its agent tile");
        }
    }

    [Fact]
    public void Without_a_farm_the_scene_is_unchanged()
    {
        var view = ColonyReader.Read(Fixture.Text("three-specs.json"));

        Assert.Equal(SceneBuilder.Build(view, []), SceneBuilder.Build(view, [], null));
        Assert.Empty(FarmItems(SceneBuilder.Build(view, [], null)));
    }

    [Fact]
    public void A_pane_covering_the_unit_square_fills_the_farm_tiles()
    {
        var pane = Assert.IsType<PolygonPrimitive>(FarmItems(Build(Farm())).First(p => p.Part == "farm_pane"));

        Assert.Equal([At(0, 0), At(1, 0), At(1, 1), At(0, 1)], pane.Points);
        Assert.Equal(Green, pane.Color);
        Assert.Equal(Fill.Solid, pane.Fill);
    }

    [Fact]
    public void Lines_triangles_and_labels_are_projected_onto_the_farm()
    {
        var items = FarmItems(Build(Farm()));
        var hovered = FarmItems(Build(Farm()).WithHover(Plot));

        var line = Assert.IsType<LinePrimitive>(Assert.Single(items, p => p.Part == "farm_line"));
        Assert.Equal((At(0.25, 0.5), At(0.25, 0.25)), (line.From, line.To));
        var triangle = Assert.IsType<PolygonPrimitive>(Assert.Single(items, p => p.Part == "farm_triangle"));
        Assert.Equal([At(0, 1), At(1, 1), At(0.5, 0.5)], triangle.Points);
        // 008 FR-024 (changed on purpose): the plot's text is its hover label, above its top corner, never drawn at rest.
        Assert.DoesNotContain(items, p => p is TextPrimitive);
        var text = Assert.IsType<TextPrimitive>(Assert.Single(hovered, p => p.Part == "label"));
        Assert.Equal("A.cs", text.Text);
        Assert.True(text.Position.Y < At(0, 0).Y, "the label is above the plot's top corner");
    }

    [Fact]
    public void The_farm_is_titled_with_its_state_label()
    {
        Assert.Contains(FarmItems(Build(Farm()).WithHover("farm")), p => p is TextPrimitive { Text: "Farm" });
        Assert.Contains(FarmItems(Build(Farm("stale")).WithHover("farm")), p => p is TextPrimitive { Text: "Farm · stale" });
    }

    private static readonly FeatureView Feature = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    /// <summary>A colony of <paramref name="buildings"/> features and the given farm (008 US5).</summary>
    private static Scene WithBuildings(int buildings, FarmLayer farm) => SceneBuilder.Build(
        ColonyView.Empty with { Features = [.. Enumerable.Range(1, buildings).Select(i => Feature with { Id = $"1{i:00}-f", Number = 100 + i })] },
        [],
        farm);

    /// <summary>A unit-square point on a farm <paramref name="depth"/> tiles deep.</summary>
    private static Point2 At(double u, double v, int depth)
    {
        var tile = Layout.FarmTile;
        var x = tile.X + (u * Layout.FarmWidth);
        var y = tile.Y + (v * depth);
        return new Point2(
            (int)Math.Round(Layout.OriginX + ((x - y) * Layout.TileWidth / 2), MidpointRounding.AwayFromZero),
            (int)Math.Round(Layout.OriginY + ((x + y) * Layout.TileHeight / 2), MidpointRounding.AwayFromZero));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void T044_the_farms_marks_fill_a_footprint_as_deep_as_the_building_rows(int buildings)
    {
        var depth = Layout.FarmDepth(buildings);
        // 008 T044, FR-018: unit u spans the 4 tiles of width, unit v the depth.
        var items = FarmItems(WithBuildings(buildings, Farm()));

        var pane = Assert.IsType<PolygonPrimitive>(items.First(p => p.Part == "farm_pane"));
        Assert.Equal([At(0, 0, depth), At(1, 0, depth), At(1, 1, depth), At(0, 1, depth)], pane.Points);
        Assert.DoesNotContain(items, p => p is TextPrimitive);
        var line = Assert.IsType<LinePrimitive>(Assert.Single(items, p => p.Part == "farm_line"));
        Assert.Equal((At(0.25, 0.5, depth), At(0.25, 0.25, depth)), (line.From, line.To));
    }

    [Fact]
    public void T044_the_farm_title_stays_at_the_top_corner_of_a_deeper_farm()
    {
        // D5: the title (shown on hover, 004) sits above the top corner, which does not move.
        static Point2? Title(Scene scene) => FarmItems(scene).OfType<TextPrimitive>().FirstOrDefault(t => t.Text.StartsWith("Farm", StringComparison.Ordinal))?.Position;

        Assert.Equal(Title(WithBuildings(3, Farm())), Title(WithBuildings(9, Farm())));
    }

    [Fact]
    public void T044_a_stale_deeper_farm_is_shaded_over_its_whole_footprint_and_marked_STALE_at_the_top()
    {
        var items = FarmItems(WithBuildings(9, Farm("stale") with { Stale = true }));
        var d = Layout.FarmDepth(9);

        var shade = Assert.IsType<PolygonPrimitive>(Assert.Single(items, p => p.Part == "stale_mark"));
        Assert.Equal([At(0, 0, d), At(1, 0, d), At(1, 1, d), At(0, 1, d)], shade.Points);
        Assert.Equal(Fill.Hatch, shade.Fill);
        var stale = Assert.IsType<TextPrimitive>(Assert.Single(items, p => p is TextPrimitive { Text: "STALE" }));
        Assert.InRange(stale.Position.Y, At(0, 0, d).Y, At(0, 0, d).Y + 24);
        Assert.InRange(stale.Position.X, At(0, 1, d).X, At(1, 0, d).X);
    }

    [Fact]
    public void T044_a_fresh_farm_has_no_stale_shade()
    {
        Assert.DoesNotContain(FarmItems(WithBuildings(9, Farm())), p => p.Part == "stale_mark");
    }

    [Fact]
    public void T044_the_deeper_farm_is_drawn_behind_the_buildings_beside_it()
    {
        var list = WithBuildings(9, Farm()).Primitives.ToList();

        var lastFarmBody = list.FindLastIndex(p => p.Kind == "farm" && p.Part is "farm_pane" or "farm_line" or "farm_triangle" or "farm_text");
        var firstBuilding = list.FindIndex(p => p.Kind == "building");
        Assert.True(lastFarmBody >= 0 && lastFarmBody < firstBuilding, $"farm body ends at {lastFarmBody}, buildings start at {firstBuilding}");
    }

    [Fact]
    public void T044_the_ground_reaches_the_deeper_farms_near_and_left_corners()
    {
        var ground = (PolygonPrimitive)WithBuildings(9, Farm()).Primitives.First(p => p.Part == "ground");
        var d = Layout.FarmDepth(9);

        Assert.True(ground.Points.Max(p => p.Y) >= At(1, 1, d).Y, "the ground reaches the farm's front corner");
        Assert.True(ground.Points.Min(p => p.X) <= At(0, 1, d).X, "the ground reaches the farm's left corner");
    }

    [Fact]
    public void The_farm_lies_on_the_ground_and_under_every_label()
    {
        var scene = Build(Farm());
        var list = scene.WithHover("farm").Primitives.ToList();
        var ground = list.FindIndex(p => p.Part == "ground");
        var pane = list.FindIndex(p => p.Part == "farm_pane");
        var firstLabel = list.FindIndex(p => p.Part == "label_box");

        Assert.True(ground >= 0 && ground < pane && pane < firstLabel, $"ground {ground}, pane {pane}, first label {firstLabel}");
        var groundPoly = (PolygonPrimitive)list[ground];
        Assert.True(groundPoly.Points.Max(p => p.Y) >= At(1, 1).Y, "the ground reaches the farm's front corner");
        Assert.True(groundPoly.Points.Min(p => p.X) <= At(0, 1).X, "the ground reaches the farm's left corner");
    }
}
