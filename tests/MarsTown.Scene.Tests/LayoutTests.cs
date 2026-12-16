namespace MarsTown.Scene.Tests;

/// <summary>Task T008: fixed isometric geometry (data-model.md Geometry) and labels (research R8).</summary>
public class LayoutTests
{
    [Theory]
    [InlineData("audit-office", 4, 2)]
    [InlineData("review-office", 8, 2)]
    public void The_offices_stand_at_their_approved_tiles(string type, int tx, int ty)
    {
        // 014 T022, T055: amended workplaces.png panel 1b, approved 2026-12-16 in Watney coordinates: each office 2 by 2 tiles;
        // moved along tx to (4, 2) and (8, 2) for the colony center at (0, 2) (developer 2026-12-16).
        Assert.Equal(new Tile(tx, ty), Layout.WorkplaceTile(type));
        Assert.Equal(2, Layout.WorkplaceSize);
    }

    [Fact]
    public void Other_place_types_have_no_office_tile()
    {
        Assert.Null(Layout.WorkplaceTile("farm"));
        Assert.Null(Layout.WorkplaceTile("architecture-place"));
    }

    private static IEnumerable<Tile> Footprint(Tile tile, int size) =>
        from dx in Enumerable.Range(0, size) from dy in Enumerable.Range(0, size) select new Tile(tile.X + dx, tile.Y + dy);

    [Fact]
    public void No_office_tile_touches_a_building_a_house_the_data_core_the_farm_an_alien_site_or_the_other_office()
    {
        var taken = new HashSet<Tile>();
        taken.UnionWith(Enumerable.Range(0, 16).SelectMany(i => Footprint(Layout.BuildingTile(i), 2)));
        taken.UnionWith(Enumerable.Range(0, 8).SelectMany(i => new[] { Layout.HouseTile(i), Layout.HouseTile(i) with { Y = Layout.HouseRowY + 1 } }));
        taken.Add(Layout.DataCoreTile);
        taken.UnionWith(Footprint(Layout.FarmTile, Layout.FarmSize));
        taken.UnionWith(Enumerable.Range(0, Layout.MaxAlienSites).SelectMany(i => Footprint(Layout.AlienSiteTile(i), Layout.AlienSiteSize)));
        var audit = Footprint(Layout.WorkplaceTile("audit-office")!.Value, Layout.WorkplaceSize).ToList();
        var review = Footprint(Layout.WorkplaceTile("review-office")!.Value, Layout.WorkplaceSize).ToList();

        Assert.Empty(audit.Intersect(taken));
        Assert.Empty(review.Intersect(taken));
        Assert.Empty(audit.Intersect(review));
    }

    [Theory]
    [InlineData(0, -3, 4)]
    [InlineData(1, -4, 4)]
    [InlineData(3, -6, 4)]
    [InlineData(4, -3, 5)]
    [InlineData(15, -6, 7)]
    [InlineData(16, -3, 4)]
    [InlineData(21, -4, 5)]
    public void Farm_figure_tile_k_runs_by_ty_ascending_then_tx_descending_from_the_near_corner_and_wraps(int k, int tx, int ty)
    {
        // 014 T022, research R13 (2026-12-16): Wrights stand on any farm tile in this fixed order.
        Assert.Equal(new Tile(tx, ty), Layout.FarmFigureTile(k));
    }

    [Fact]
    public void Every_farm_figure_tile_is_inside_the_farm_and_the_first_sixteen_differ()
    {
        var farm = Footprint(Layout.FarmTile, Layout.FarmSize).ToHashSet();
        var tiles = Enumerable.Range(0, 40).Select(Layout.FarmFigureTile).ToList();

        Assert.All(tiles, t => Assert.Contains(t, farm));
        Assert.Equal(16, tiles.Take(16).Distinct().Count());
    }

    [Fact]
    public void A_tile_projects_to_a_64_by_32_diamond_from_the_fixed_origin()
    {
        Assert.Equal(new Point2(Layout.OriginX, Layout.OriginY), Layout.Project(0, 0));
        Assert.Equal(new Point2(Layout.OriginX + 32, Layout.OriginY + 16), Layout.Project(1, 0));
        Assert.Equal(new Point2(Layout.OriginX - 32, Layout.OriginY + 16), Layout.Project(0, 1));
        Assert.Equal(new Point2(Layout.OriginX, Layout.OriginY + 32), Layout.Project(1, 1));
    }

    [Theory]
    [InlineData(0, 15, 6)]
    [InlineData(1, 15, 11)]
    [InlineData(2, 15, 16)]
    [InlineData(5, 15, 31)]
    public void Alien_site_k_stands_at_tile_15_6_plus_5k(int index, int tx, int ty)
    {
        // 009 T050, FR-018; first tile (15, 6) in Watney coordinates and pitch 5 approved by the developer 2026-12-16.
        Assert.Equal(new Tile(tx, ty), Layout.AlienSiteTile(index));
        Assert.Equal((15, 6, 5, 4, 6), (Layout.AlienSiteFirstX, Layout.AlienSiteFirstY, Layout.AlienSitePitch, Layout.AlienSiteSize, Layout.MaxAlienSites));
    }

    [Fact]
    public void Each_next_alien_site_is_160_px_left_and_80_px_down_of_the_one_before()
    {
        var one = Layout.AlienSiteTile(0);
        var two = Layout.AlienSiteTile(1);

        var a = Layout.Project(one.X, one.Y);
        var b = Layout.Project(two.X, two.Y);

        Assert.Equal((-160, 80), (b.X - a.X, b.Y - a.Y));
    }

    [Fact]
    public void No_alien_site_touches_a_building_the_farm_the_house_row_or_another_site()
    {
        static IEnumerable<Tile> Cells(Tile top, int size) =>
            Enumerable.Range(0, size).SelectMany(dx => Enumerable.Range(0, size).Select(dy => new Tile(top.X + dx, top.Y + dy)));

        var taken = new HashSet<Tile>(Enumerable.Range(0, 40).SelectMany(i => Cells(Layout.BuildingTile(i), 3)));
        taken.UnionWith(Cells(Layout.FarmTile, Layout.FarmSize));
        taken.UnionWith(Enumerable.Range(0, 20).Select(Layout.HouseTile).Append(Layout.DataCoreTile));
        var sites = Enumerable.Range(0, Layout.MaxAlienSites).Select(i => Cells(Layout.AlienSiteTile(i), Layout.AlienSiteSize).ToList()).ToList();

        Assert.All(sites, cells => Assert.DoesNotContain(cells, taken.Contains));
        Assert.Equal(sites.Sum(c => c.Count), sites.SelectMany(c => c).Distinct().Count());
    }

    [Fact]
    public void The_data_core_stands_in_the_first_spot_of_the_house_row()
    {
        // docs/style-guide/map.md, Growth directions (developer decision, 2026-12-16).
        Assert.Equal(new Tile(0, 0), Layout.DataCoreTile);
    }

    [Theory]
    [InlineData(0, 3, 6)]
    [InlineData(1, 6, 6)]
    [InlineData(3, 12, 6)]
    [InlineData(4, 3, 9)]
    [InlineData(9, 6, 12)]
    public void Buildings_go_in_colony_order_four_per_row_from_tile_3_6_with_pitch_three(int index, int tx, int ty)
    {
        Assert.Equal(new Tile(tx, ty), Layout.BuildingTile(index));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 4)]
    [InlineData(5, 12)]
    public void Houses_follow_the_data_core_in_the_row_at_y_zero_with_pitch_two(int index, int tx)
    {
        Assert.Equal(new Tile(tx, 0), Layout.HouseTile(index));
    }

    [Fact]
    public void Two_objects_with_the_same_label_are_numbered_in_colony_order()
    {
        Assert.Equal(
            ["Hodor", "Floyd", "Hodor (2)", "Hodor (3)", "Floyd (2)"],
            Layout.UniqueLabels(["Hodor", "Floyd", "Hodor", "Hodor", "Floyd"]));
    }

    [Fact]
    public void A_label_that_fits_is_kept_whole()
    {
        Assert.Equal(new Label("004 Map", "004 Map"), Layout.Shorten("004 Map", 10));
    }

    [Fact]
    public void A_long_label_is_shortened_with_an_ellipsis_and_keeps_its_full_name()
    {
        var label = Layout.Shorten("004 Map, UI Shell and Watney's Data Core", 20);

        Assert.Equal("004 Map, UI Shell...", label.Text);
        Assert.Equal("004 Map, UI Shell and Watney's Data Core", label.FullName);
    }

    [Fact]
    public void A_building_tile_projects_to_fixed_pixels()
    {
        var tile = Layout.BuildingTile(7);

        Assert.Equal(new Point2(688, 400), Layout.Project(tile.X, tile.Y));
    }

    [Fact]
    public void The_origin_is_a_fixed_constant()
    {
        // Watney coordinates (developer decision 2026-12-16): the data core is tile (0, 0) and keeps its screen point.
        Assert.Equal((592, 64), (Layout.OriginX, Layout.OriginY));
        Assert.Equal(new Point2(592, 64), Layout.Project(Layout.DataCoreTile.X, Layout.DataCoreTile.Y));
    }
}
