namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Task T060, US10: the colony center on the map at tile (-2, 0), 2 by 2, with Picard inside (FR-024, D5).</summary>
public sealed class Us10ColonyCenterTests
{
    private const string Center = "colony-center";

    private static AgentView Picard(string? place = Center, string animation = "welding") =>
        new("Picard", "house:picard", null) { Presence = [new(animation == "sleeping" ? "sleeping" : "working", animation, place, false, null, null)] };

    private static List<Primitive> Of(Scene scene, string id) => [.. scene.Primitives.Where(p => p.ObjectId == id)];

    private static bool Overlaps(Tile a, int sizeA, Tile b, int sizeB) =>
        a.X < b.X + sizeB && b.X < a.X + sizeA && a.Y < b.Y + sizeB && b.Y < a.Y + sizeA;

    [Fact]
    public void Sc1_the_center_stands_at_tile_0_2_two_by_two_and_overlaps_nothing()
    {
        Assert.Equal(new Tile(0, 2), Layout.ColonyCenterTile);
        Assert.Equal(2, Layout.ColonyCenterSize);
        var others = new List<(string, Tile, int)> { ("data core", Layout.DataCoreTile, 1) };
        Assert.False(
            Layout.ColonyCenterTile.X < Layout.FarmTile.X + Layout.FarmWidth && Layout.FarmTile.X < Layout.ColonyCenterTile.X + Layout.ColonyCenterSize
                && Layout.ColonyCenterTile.Y < Layout.FarmTile.Y + Layout.FarmDepth(52) && Layout.FarmTile.Y < Layout.ColonyCenterTile.Y + Layout.ColonyCenterSize,
            "the colony center overlaps the farm");
        others.AddRange(new[] { "audit-office", "review-office" }.Select(t => (t, Layout.WorkplaceTile(t)!.Value, Layout.WorkplaceSize)));
        others.AddRange(Enumerable.Range(0, 10).Select(i => ($"house {i}", Layout.HouseTile(i), 1)));
        others.AddRange(Enumerable.Range(0, 52).Select(i => ($"building {i}", Layout.BuildingTile(i), 2)));
        others.AddRange(Enumerable.Range(0, Layout.MaxAlienSites).Select(i => ($"alien site {i}", Layout.AlienSiteTile(i), Layout.AlienSiteSize)));

        Assert.Empty(others.Where(o => Overlaps(Layout.ColonyCenterTile, Layout.ColonyCenterSize, o.Item2, o.Item3)).Select(o => o.Item1));
    }

    [Theory]
    [InlineData("empty.json")]
    [InlineData("three-specs.json")]
    [InlineData("agents.json")]
    public void Sc4_every_colony_draws_the_center_on_its_tile_even_without_a_colony_center_object(string fixture)
    {
        var scene = SceneBuilder.Build(ColonyReader.Read(Fixture.Text(fixture)));

        var floor = Of(scene, Center).OfType<PolygonPrimitive>().Single(p => p.Part == "plaza");
        Assert.Equal(Shapes(Layout.ColonyCenterTile), floor.Points);
        Assert.All(Of(scene, Center), p => Assert.Equal(Center, p.Kind));
    }

    [Fact]
    public void Sc2_with_Picard_at_the_center_his_figure_stands_inside_and_the_roof_is_cut_away()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Agents = [Picard()] });

        var body = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "agent:picard" && p.Part == "agent");
        var feet = new Point2((body.Points.Min(p => p.X) + body.Points.Max(p => p.X)) / 2, body.Points.Max(p => p.Y) + 2);
        Assert.Equal(Layout.Project(Layout.ColonyCenterTile.X + 1, Layout.ColonyCenterTile.Y + 1), feet);
        Assert.Contains(Of(scene, Center), p => p.Part == "cutaway");
        Assert.DoesNotContain(Of(scene, Center), p => p.Part == "roof");
        Assert.True(scene.Primitives.ToList().FindIndex(p => p.ObjectId == "agent:picard") > scene.Primitives.ToList().FindLastIndex(p => p.ObjectId == Center && p.Part != "cutaway"), "Picard is drawn over the center");
    }

    [Theory]
    [InlineData(null, "welding")]
    [InlineData(Center, "sleeping")]
    public void Sc2_with_no_one_inside_the_center_keeps_its_roof(string? place, string animation)
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Agents = [Picard(place, animation)] });

        Assert.Contains(Of(scene, Center), p => p.Part == "roof");
        Assert.DoesNotContain(Of(scene, Center), p => p.Part == "cutaway");
    }

    [Fact]
    public void Sc3_the_hover_label_names_Picard_when_he_is_inside()
    {
        var with = SceneBuilder.Build(ColonyView.Empty with { Agents = [Picard()] });
        var without = SceneBuilder.Build(ColonyView.Empty);

        Assert.Equal(["Colony center · Picard"], Us1ColonyTests.Labels(with, Center));
        Assert.Equal(["Colony center"], Us1ColonyTests.Labels(without, Center));
    }

    [Fact]
    public void Sc5_the_sample_sheet_draws_the_center_with_the_map_drawing()
    {
        var sheet = SampleSheet.Build(["colony-center"]);
        var map = SceneBuilder.Build(ColonyView.Empty);

        Assert.Equal(Of(map, Center), sheet.Primitives.Where(p => p.ObjectId == Center && SampleSheet.Band(p) == 0).ToList());
        Assert.Equal(map.Labels.Where(p => p.ObjectId == Center), sheet.Labels.Where(p => p.ObjectId == Center));
    }

    private static Point2[] Shapes(Tile tile) =>
        [Layout.Project(tile.X, tile.Y), Layout.Project(tile.X + 2, tile.Y), Layout.Project(tile.X + 2, tile.Y + 2), Layout.Project(tile.X, tile.Y + 2)];
}
