namespace MarsTown.Scene.Tests;

/// <summary>Task T008: fixed isometric geometry (data-model.md Geometry) and labels (research R8).</summary>
public class LayoutTests
{
    [Fact]
    public void A_tile_projects_to_a_64_by_32_diamond_from_the_fixed_origin()
    {
        Assert.Equal(new Point2(Layout.OriginX, Layout.OriginY), Layout.Project(0, 0));
        Assert.Equal(new Point2(Layout.OriginX + 32, Layout.OriginY + 16), Layout.Project(1, 0));
        Assert.Equal(new Point2(Layout.OriginX - 32, Layout.OriginY + 16), Layout.Project(0, 1));
        Assert.Equal(new Point2(Layout.OriginX, Layout.OriginY + 32), Layout.Project(1, 1));
    }

    [Theory]
    [InlineData(0, 15, 0)]
    [InlineData(1, 15, 5)]
    [InlineData(2, 15, 10)]
    [InlineData(5, 15, 25)]
    public void Alien_site_k_stands_at_tile_15_5k(int index, int tx, int ty)
    {
        // 009 T050, FR-018; first tile (15, 0) and pitch 5 approved by the developer 2026-12-16.
        Assert.Equal(new Tile(tx, ty), Layout.AlienSiteTile(index));
        Assert.Equal((15, 5, 4, 6), (Layout.AlienSiteFirstX, Layout.AlienSitePitch, Layout.AlienSiteSize, Layout.MaxAlienSites));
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
        Assert.Equal(new Tile(0, -6), Layout.DataCoreTile);
    }

    [Theory]
    [InlineData(0, 3, 0)]
    [InlineData(1, 6, 0)]
    [InlineData(3, 12, 0)]
    [InlineData(4, 3, 3)]
    [InlineData(9, 6, 6)]
    public void Buildings_go_in_colony_order_four_per_row_from_tile_three_with_pitch_three(int index, int tx, int ty)
    {
        Assert.Equal(new Tile(tx, ty), Layout.BuildingTile(index));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 4)]
    [InlineData(5, 12)]
    public void Houses_follow_the_data_core_in_the_row_at_y_minus_six_with_pitch_two(int index, int tx)
    {
        Assert.Equal(new Tile(tx, -6), Layout.HouseTile(index));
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

        Assert.Equal(new Point2(Layout.OriginX + 288, Layout.OriginY + 240), Layout.Project(tile.X, tile.Y));
    }

    [Fact]
    public void The_origin_is_a_fixed_constant()
    {
        Assert.Equal((400, 160), (Layout.OriginX, Layout.OriginY));
    }
}
