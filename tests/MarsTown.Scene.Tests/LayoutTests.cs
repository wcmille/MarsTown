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
        taken.UnionWith(FarmFootprint(16));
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
        var farm = FarmFootprint(0).ToHashSet();
        var tiles = Enumerable.Range(0, 40).Select(k => Layout.FarmFigureTile(k)).ToList();

        Assert.All(tiles, t => Assert.Contains(t, farm));
        Assert.Equal(16, tiles.Take(16).Distinct().Count());
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(8, 2)]
    [InlineData(9, 3)]
    [InlineData(12, 3)]
    [InlineData(13, 4)]
    [InlineData(17, 5)]
    public void The_farm_is_as_deep_as_the_building_rows(int buildings, int rows)
    {
        // 008 T038, FR-018, US5 sc.1, SC-006: the last row's far edge (first row ty + pitch x (rows - 1) + 2) minus the
        // farm's top ty, at least 4; computed from the constants so a move of the first building row moves the farm too.
        var farEdge = Layout.BuildingFirstY + (Layout.BuildingPitch * (rows - 1)) + 2;
        var expected = rows == 0 ? 4 : Math.Max(4, farEdge - Layout.FarmTile.Y);

        Assert.Equal(expected, Layout.FarmDepth(buildings));
    }

    [Fact]
    public void With_the_first_building_row_at_ty_8_the_farm_is_4_6_9_12_15_deep()
    {
        // SC-006 at today's first building row (ty 8, moved from 6 by 004 T081): max(4, 3 x rows + 3). Changes on purpose when the row moves.
        Assert.Equal(8, Layout.BuildingFirstY);
        Assert.Equal([4, 6, 6, 9, 12, 15, 18], new[] { 0, 1, 4, 5, 9, 13, 17 }.Select(n => Layout.FarmDepth(n)));
    }

    [Fact]
    public void The_farms_near_edge_is_the_far_edge_of_the_last_building_row_and_never_under_four()
    {
        // 008 T038, US5 sc.2 and the 4 by 4 minimum, for any count.
        for (var n = 0; n <= 60; n++)
        {
            var extent = n == 0 ? 0 : Layout.BuildingTile(n - 1).Y + 2 - Layout.FarmTile.Y; // a building is 2 tiles deep
            Assert.Equal(Math.Max(Layout.FarmMinDepth, extent), Layout.FarmDepth(n));
            Assert.True(Layout.FarmDepth(n) >= 4, $"{n} buildings");
        }
    }

    /// <summary>The farm's tiles with <paramref name="buildings"/> buildings: <see cref="Layout.FarmWidth"/> by <see cref="Layout.FarmDepth"/>.</summary>
    private static IEnumerable<Tile> FarmFootprint(int buildings) =>
        from dx in Enumerable.Range(0, Layout.FarmWidth)
        from dy in Enumerable.Range(0, Layout.FarmDepth(buildings))
        select new Tile(Layout.FarmTile.X + dx, Layout.FarmTile.Y + dy);

    [Fact]
    public void The_farm_overlaps_no_other_object_at_any_building_count()
    {
        // 008 T040, FR-019, US5 sc.3: buildings, 12 houses and their agent tiles, the data core, the colony center
        // (-2, 0), the offices and the alien sites.
        var fixedTaken = new HashSet<Tile>(Enumerable.Range(0, 12).SelectMany(i => new[] { Layout.HouseTile(i), Layout.HouseTile(i) with { Y = Layout.HouseRowY + 1 } }));
        fixedTaken.Add(Layout.DataCoreTile);
        fixedTaken.UnionWith(Footprint(new Tile(-2, 0), 2));
        fixedTaken.UnionWith(Footprint(Layout.WorkplaceTile("audit-office")!.Value, Layout.WorkplaceSize));
        fixedTaken.UnionWith(Footprint(Layout.WorkplaceTile("review-office")!.Value, Layout.WorkplaceSize));
        fixedTaken.UnionWith(Enumerable.Range(0, Layout.MaxAlienSites).SelectMany(i => Footprint(Layout.AlienSiteTile(i), Layout.AlienSiteSize)));
        for (var n = 0; n <= 40; n++)
        {
            var taken = new HashSet<Tile>(fixedTaken);
            taken.UnionWith(Enumerable.Range(0, n).SelectMany(i => Footprint(Layout.BuildingTile(i), 2)));

            Assert.DoesNotContain(FarmFootprint(n), taken.Contains);
        }
    }

    [Theory]
    [InlineData(5)]
    [InlineData(9)]
    public void The_farms_near_edge_is_level_with_the_last_building_rows_far_edge(int buildings)
    {
        // 008 T040, US5 sc.3.
        var nearEdge = FarmFootprint(buildings).Max(t => t.Y) + 1;

        Assert.Equal(Layout.BuildingTile(buildings - 1).Y + 2, nearEdge);
    }

    [Fact]
    public void The_farm_keeps_its_width_and_top_tile()
    {
        Assert.Equal(4, Layout.FarmWidth);
        Assert.Equal(new Tile(-6, 4), Layout.FarmTile);
    }

    [Fact]
    public void On_the_4_by_4_farm_the_figure_tiles_are_todays()
    {
        // 008 T043, US5 sc.5.
        Assert.All(Enumerable.Range(0, 41), k => Assert.Equal(Layout.FarmFigureTile(k), Layout.FarmFigureTile(k, 4)));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(13)]
    public void On_a_deeper_farm_figures_keep_their_first_sixteen_tiles_then_use_the_new_rows_and_wrap(int depth)
    {
        // 008 T043, FR-021, D4: ty ascending, then tx descending from (-3, 4); wraps after 4 x depth tiles.
        var tiles = Enumerable.Range(0, (4 * depth) + 1).Select(k => Layout.FarmFigureTile(k, depth)).ToList();

        Assert.Equal(Enumerable.Range(0, 16).Select(k => Layout.FarmFigureTile(k, 4)), tiles.Take(16));
        Assert.Equal(Enumerable.Range(0, 4 * depth).Select(s => new Tile(-3 - (s % 4), 4 + (s / 4))), tiles.Take(4 * depth));
        Assert.Equal(tiles[0], tiles[4 * depth]);
        Assert.Equal(4 * depth, tiles.Take(4 * depth).Distinct().Count());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(15)]
    public void Every_figure_tile_lies_inside_the_farm_of_that_depth(int buildings)
    {
        var farm = FarmFootprint(buildings).ToHashSet();
        var depth = Layout.FarmDepth(buildings);

        Assert.All(Enumerable.Range(0, 100).Select(k => Layout.FarmFigureTile(k, depth)), t => Assert.Contains(t, farm));
        Assert.Equal(4 * depth, Enumerable.Range(0, 4 * depth).Select(k => Layout.FarmFigureTile(k, depth)).Distinct().Count());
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
    [InlineData(0, 4)]
    [InlineData(6, 4)]
    [InlineData(7, 5)]
    [InlineData(8, 6)]
    [InlineData(10, 7)]
    [InlineData(20, 14)]
    public void The_building_line_reaches_past_the_house_row(int houses, int perRow)
    {
        // 004 T089, FR-029, FR-030.
        Assert.Equal(perRow, Layout.BuildingsPerRow(houses));
        Assert.Equal(new Tile(3 + (3 * (perRow - 1)), 8), Layout.BuildingTile(perRow - 1, perRow));
        Assert.Equal(new Tile(3, 11), Layout.BuildingTile(perRow, perRow));
        Assert.Equal(new Tile((3 * perRow) + 3, 8), Layout.AlienSiteTile(0, perRow));
        Assert.Equal(6, Layout.FarmDepth(perRow, perRow));
        Assert.Equal(9, Layout.FarmDepth(perRow + 1, perRow));
    }

    [Theory]
    [InlineData(0, 15, 8)]
    [InlineData(1, 15, 13)]
    [InlineData(2, 15, 18)]
    [InlineData(5, 15, 33)]
    public void Alien_site_k_stands_at_tile_15_8_plus_5k(int index, int tx, int ty)
    {
        // 009 T050, FR-018; first tile (15, 6) in Watney coordinates and pitch 5 approved by the developer 2026-12-16.
        Assert.Equal(new Tile(tx, ty), Layout.AlienSiteTile(index));
        Assert.Equal((15, 8, 5, 4, 6), (Layout.AlienSiteTile(0).X, Layout.AlienSiteFirstY, Layout.AlienSitePitch, Layout.AlienSiteSize, Layout.MaxAlienSites));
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
        taken.UnionWith(FarmFootprint(40));
        taken.UnionWith(Enumerable.Range(0, 20).Select(Layout.HouseTile).Append(Layout.DataCoreTile));
        var sites = Enumerable.Range(0, Layout.MaxAlienSites).Select(i => Cells(Layout.AlienSiteTile(i), Layout.AlienSiteSize).ToList()).ToList();

        Assert.All(sites, cells => Assert.DoesNotContain(cells, taken.Contains));
        Assert.Equal(sites.Sum(c => c.Count), sites.SelectMany(c => c).Distinct().Count());
    }

    [Fact]
    public void T081_building_and_alien_site_tiles_follow_the_constants_and_the_first_row_is_level()
    {
        for (var i = 0; i <= 40; i++)
        {
            Assert.Equal(new Tile(Layout.BuildingFirstX + (Layout.BuildingPitch * (i % 4)), Layout.BuildingFirstY + (Layout.BuildingPitch * (i / 4))), Layout.BuildingTile(i));
        }

        Assert.Equal(Layout.BuildingFirstY, Layout.AlienSiteFirstY);
        Assert.Equal(new Tile(3, 8), Layout.BuildingTile(0));
        Assert.Equal(new Tile(3, 11), Layout.BuildingTile(4));
    }

    [Fact]
    public void T081_the_offices_stand_two_tiles_right_of_the_colony_center_and_four_tiles_above_the_first_row()
    {
        var audit = Layout.WorkplaceTile("audit-office")!.Value;
        var review = Layout.WorkplaceTile("review-office")!.Value;

        Assert.Equal(2 * Layout.WorkplaceSize, review.X - audit.X);
        Assert.Equal(2, audit.X - (Layout.ColonyCenterTile.X + Layout.ColonyCenterSize));
        Assert.All(new[] { audit, review }, o => Assert.True(Layout.BuildingFirstY - (o.Y + Layout.WorkplaceSize) >= 4, $"only {Layout.BuildingFirstY - (o.Y + Layout.WorkplaceSize)} tiles between the office and the first row"));
    }

    [Fact]
    public void T081_no_place_shares_a_tile_with_up_to_41_buildings()
    {
        var buildings = Enumerable.Range(0, 41).SelectMany(i => Footprint(Layout.BuildingTile(i), 2)).ToHashSet();
        var places = new List<(string Name, Tile Tile, int Size)>
        {
            ("data core", Layout.DataCoreTile, 1),
            ("colony center", Layout.ColonyCenterTile, Layout.ColonyCenterSize),
            ("audit office", Layout.WorkplaceTile("audit-office")!.Value, Layout.WorkplaceSize),
            ("review office", Layout.WorkplaceTile("review-office")!.Value, Layout.WorkplaceSize),
        };
        places.AddRange(Enumerable.Range(0, 12).Select(i => ($"house {i}", Layout.HouseTile(i), 1)));
        places.AddRange(Enumerable.Range(0, Layout.MaxAlienSites).Select(k => ($"alien site {k}", Layout.AlienSiteTile(k), Layout.AlienSiteSize)));

        Assert.Empty(places.Where(p => Footprint(p.Tile, p.Size).Any(buildings.Contains)).Select(p => p.Name));
        Assert.All(Enumerable.Range(0, 42), n => Assert.DoesNotContain(FarmFootprint(n), Enumerable.Range(0, n).SelectMany(i => Footprint(Layout.BuildingTile(i), 2)).ToHashSet().Contains));
    }

    [Fact]
    public void The_data_core_stands_in_the_first_spot_of_the_house_row()
    {
        // docs/style-guide/map.md, Growth directions (developer decision, 2026-12-16).
        Assert.Equal(new Tile(0, 0), Layout.DataCoreTile);
    }

    [Theory]
    [InlineData(0, 3, 8)]
    [InlineData(1, 6, 8)]
    [InlineData(3, 12, 8)]
    [InlineData(4, 3, 11)]
    [InlineData(9, 6, 14)]
    public void Buildings_go_in_colony_order_four_per_row_from_tile_3_8_with_pitch_three(int index, int tx, int ty)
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

        Assert.Equal(new Point2(624, 432), Layout.Project(tile.X, tile.Y));
    }

    [Fact]
    public void The_origin_is_a_fixed_constant()
    {
        // Watney coordinates (developer decision 2026-12-16): the data core is tile (0, 0) and keeps its screen point.
        Assert.Equal((592, 64), (Layout.OriginX, Layout.OriginY));
        Assert.Equal(new Point2(592, 64), Layout.Project(Layout.DataCoreTile.X, Layout.DataCoreTile.Y));
    }
}
