namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Feature 8's farm drawn on the map: the scene's one input for it (008 T016).</summary>
public class FarmLayerTests
{
    private static readonly Rgba Green = new(46, 125, 50);
    private static readonly Rgba Light = new(200, 240, 160);

    private static FarmLayer Farm(string? label = null) => new(label, [
        new FarmMark(FarmMarkKind.Pane, [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], Green),
        new FarmMark(FarmMarkKind.Label, [new(0.5, 0.5)], Light, "A.cs"),
        new FarmMark(FarmMarkKind.Line, [new(0.25, 0.5), new(0.25, 0.25)], Light),
        new FarmMark(FarmMarkKind.Triangle, [new(0, 1), new(1, 1), new(0.5, 0.5)], Light),
    ]);

    private static Scene Build(FarmLayer? farm) =>
        SceneBuilder.Build(ColonyReader.Read(Fixture.Text("three-specs.json")), [], farm);

    private static List<Primitive> FarmItems(Scene scene) => [.. scene.Primitives.Where(p => p.ObjectId == "farm")];

    private static Point2 At(double u, double v)
    {
        var tile = Layout.FarmTile;
        var x = tile.X + (u * Layout.FarmSize);
        var y = tile.Y + (v * Layout.FarmSize);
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
            tile.X < farm.X + Layout.FarmSize && farm.X < tile.X + size && tile.Y < farm.Y + Layout.FarmSize && farm.Y < tile.Y + size;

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

        var line = Assert.IsType<LinePrimitive>(Assert.Single(items, p => p.Part == "farm_line"));
        Assert.Equal((At(0.25, 0.5), At(0.25, 0.25)), (line.From, line.To));
        var triangle = Assert.IsType<PolygonPrimitive>(Assert.Single(items, p => p.Part == "farm_triangle"));
        Assert.Equal([At(0, 1), At(1, 1), At(0.5, 0.5)], triangle.Points);
        var text = Assert.IsType<TextPrimitive>(Assert.Single(items, p => p.Part == "farm_text"));
        Assert.Equal("A.cs", text.Text);
        Assert.Equal(At(0.5, 0.5), text.Position);
    }

    [Fact]
    public void The_farm_is_titled_with_its_state_label()
    {
        Assert.Contains(FarmItems(Build(Farm()).WithHover("farm")), p => p is TextPrimitive { Text: "Farm" });
        Assert.Contains(FarmItems(Build(Farm("stale")).WithHover("farm")), p => p is TextPrimitive { Text: "Farm · stale" });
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
