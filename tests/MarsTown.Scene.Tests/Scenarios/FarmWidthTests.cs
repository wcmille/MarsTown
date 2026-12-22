using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 008 T049 (FR-022, FR-023, SC-007): the farm widens toward -tx by as many tiles as the building lines gain over
/// four buildings (004 FR-029); its near edge stays at tx -2.
/// </summary>
public class FarmWidthTests
{
    private const string Now = "2026-12-16T10:00:05.000Z";
    private static readonly FeatureView Feature = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    [Fact]
    public void The_farm_is_4_7_and_13_tiles_wide_for_4_5_and_7_buildings_in_a_line()
    {
        Assert.Equal([4, 7, 13], new[] { 4, 5, 7 }.Select(Layout.FarmWidthFor));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(14)]
    public void The_width_grows_with_the_building_line_and_the_near_edge_stays_at_tx_minus_2(int perRow)
    {
        var width = Layout.FarmWidthFor(perRow);

        Assert.Equal(4 + (Layout.BuildingPitch * (perRow - Layout.MinBuildingsPerRow)), width);
        Assert.Equal(new Tile(-2 - width, 4), Layout.FarmTileFor(perRow));
    }

    [Fact]
    public void With_four_buildings_in_a_line_the_farm_is_todays()
    {
        Assert.Equal(Layout.FarmWidth, Layout.FarmWidthFor(Layout.MinBuildingsPerRow));
        Assert.Equal(new Tile(-6, 4), Layout.FarmTileFor(Layout.MinBuildingsPerRow));
    }

    private static IEnumerable<Tile> Tiles(Tile tile, int sizeX, int sizeY) =>
        from dx in Enumerable.Range(0, sizeX)
        from dy in Enumerable.Range(0, sizeY)
        select new Tile(tile.X + dx, tile.Y + dy);

    [Fact]
    public void The_wider_farm_overlaps_nothing_for_0_to_40_buildings_and_0_to_20_houses()
    {
        for (var houses = 0; houses <= 20; houses++)
        {
            var perRow = Layout.BuildingsPerRow(houses);
            var others = new HashSet<Tile>(Tiles(Layout.DataCoreTile, 1, 1));
            others.UnionWith(Tiles(Layout.ColonyCenterTile, Layout.ColonyCenterSize, Layout.ColonyCenterSize));
            others.UnionWith(Tiles(Layout.WorkplaceTile("audit-office")!.Value, Layout.WorkplaceSize, Layout.WorkplaceSize));
            others.UnionWith(Tiles(Layout.WorkplaceTile("review-office")!.Value, Layout.WorkplaceSize, Layout.WorkplaceSize));
            for (var h = 0; h < houses; h++)
            {
                others.UnionWith(Tiles(Layout.HouseTile(h), 2, 2)); // the house and its agent's tile
            }

            for (var s = 0; s < Layout.MaxAlienSites; s++)
            {
                others.UnionWith(Tiles(Layout.AlienSiteTile(s, perRow), Layout.AlienSiteSize, Layout.AlienSiteSize));
            }

            for (var buildings = 0; buildings <= 40; buildings++)
            {
                var all = new HashSet<Tile>(others);
                for (var b = 0; b < buildings; b++)
                {
                    all.UnionWith(Tiles(Layout.BuildingTile(b, perRow), 2, 2));
                }

                var farm = Tiles(Layout.FarmTileFor(perRow), Layout.FarmWidthFor(perRow), Layout.FarmDepth(buildings, perRow));
                Assert.False(farm.Any(all.Contains), $"{houses} houses, {buildings} buildings");
            }
        }
    }

    [Theory]
    [InlineData(5, 6)]
    [InlineData(5, 9)]
    [InlineData(7, 4)]
    [InlineData(7, 12)]
    public void Figures_fill_the_four_near_columns_first_then_the_added_ones_and_wrap_after_every_tile(int perRow, int depth)
    {
        // FR-023: the k-th tile is today's for k below 4 x depth; the added columns come next, ty ascending, tx descending.
        var width = Layout.FarmWidthFor(perRow);
        var tiles = Enumerable.Range(0, (width * depth) + 1).Select(k => Layout.FarmFigureTile(k, depth, perRow)).ToList();
        var farm = Tiles(Layout.FarmTileFor(perRow), width, depth).ToHashSet();

        Assert.Equal(Enumerable.Range(0, 4 * depth).Select(k => Layout.FarmFigureTile(k, depth)), tiles.Take(4 * depth));
        var added = width - 4;
        Assert.Equal(
            Enumerable.Range(0, added * depth).Select(s => new Tile(-7 - (s % added), 4 + (s / added))),
            tiles.Skip(4 * depth).Take(added * depth));
        Assert.Equal(width * depth, tiles.Take(width * depth).Distinct().Count());
        Assert.All(tiles, t => Assert.Contains(t, farm));
        Assert.Equal(tiles[0], tiles[width * depth]);
    }

    [Fact]
    public void With_four_buildings_in_a_line_the_figure_tiles_are_todays()
    {
        Assert.All(Enumerable.Range(0, 60), k => Assert.Equal(Layout.FarmFigureTile(k, 6), Layout.FarmFigureTile(k, 6, Layout.MinBuildingsPerRow)));
    }

    /// <summary>A colony of <paramref name="buildings"/> features and <paramref name="houses"/> housed agents.</summary>
    private static ColonyView Colony(int buildings, int houses, params AgentView[] more) => ColonyView.Empty with
    {
        Features = [.. Enumerable.Range(1, buildings).Select(i => Feature with { Id = $"1{i:00}-f", Number = 100 + i })],
        Agents = [.. Enumerable.Range(0, houses).Select(i => new AgentView($"A{i}", $"house:a{i}", null)), .. more],
        PresenceAt = Now,
    };

    [Theory]
    [InlineData(4, 0)]
    [InlineData(5, 7)]
    [InlineData(7, 10)]
    public void The_farm_tiles_follow_the_colonys_buildings_in_a_line(int perRow, int houses)
    {
        var view = Colony(5, houses);

        Assert.Equal((Layout.FarmWidthFor(perRow), Layout.FarmDepth(5, perRow)), SceneBuilder.FarmTiles(view));
    }

    private static readonly FarmLayer UnitPane = new(null, [new FarmMark(FarmMarkKind.Pane, [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], new Rgba(46, 125, 50))]);

    [Fact]
    public void A_pane_over_the_unit_square_fills_the_wider_farm()
    {
        var view = Colony(5, 7); // 5 buildings in a line
        var (width, depth) = (Layout.FarmWidthFor(5), Layout.FarmDepth(5, 5));
        var tile = Layout.FarmTileFor(5);

        var pane = Assert.IsType<PolygonPrimitive>(SceneBuilder.Build(view, [], UnitPane).Primitives.First(p => p.Part == "farm_pane"));

        Assert.Equal(
            [Layout.Project(tile.X, tile.Y), Layout.Project(tile.X + width, tile.Y), Layout.Project(tile.X + width, tile.Y + depth), Layout.Project(tile.X, tile.Y + depth)],
            pane.Points);
    }

    [Fact]
    public void A_figure_past_the_four_near_columns_stands_in_an_added_column()
    {
        var depth = Layout.FarmDepth(1, 5);
        var rows = Enumerable.Range(0, (4 * depth) + 1)
            .Select(i => new PresenceView("working", "welding", "farm", false, null, null) { WorktreePath = $"C:/w/{i:000}" });
        var wright = new AgentView("Wright", "house:wright", null) { WorkplaceTypes = ["farm"], Presence = [.. rows] };
        var view = Colony(1, 6, wright); // 7 houses: 5 buildings in a line
        var scene = SceneBuilder.Build(view, [], null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions());

        var feet = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "agent_shadow")
            .Select(p => new Point2((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2));
        var added = Layout.Project(-7, 4);

        Assert.Contains(added with { Y = added.Y + (Layout.TileHeight / 2) }, feet);
    }
}
