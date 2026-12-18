using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 6 (T037, T039): a feature building stands inset on its lot. The `lot` is the full 2 by 2 diamond at
/// ground level, drawn first; the body is the lot moved in by 1/4 tile (FR-017, FR-018, SC-009).
/// </summary>
public class Us6LotTests
{
    /// <summary>Parts of the body: everything of the building but the lot, the stakes, the stale hatch and the labels.</summary>
    private static readonly HashSet<string> BodyParts = new(StringComparer.Ordinal)
    {
        "floor_solid", "floor_tentative", "floor_outline", "floor_line", "roof", "cutaway", "blueprint", "blueprint_grid",
        "floor_hologram", "window", "roof_flag_pole", "roof_flag",
    };

    public static TheoryData<string, int, int> Stages => new()
    {
        { "blueprint", 0, 0 },
        { "hologram", 0, 0 },
        { "annotated-hologram", 0, 8 },
        { "solid", 4, 6 },
        { "solid", 10, 0 },
        { "solid", 10, 30 },
    };

    [Theory]
    [MemberData(nameof(Stages))]
    public void Sc1_every_stage_has_one_lot_the_full_2_by_2_diamond_drawn_first_with_a_plain_edge(string stage, int done, int remaining)
    {
        foreach (var status in new[] { "Draft", "Planned" })
        {
            var scene = Build(stage, status, done, remaining);

            var lots = Polygons(scene, "lot");
            Assert.Single(lots);
            Assert.Equal(Diamond(0), lots[0].Points.ToArray());
            Assert.Equal("building", lots[0].Kind);
            Assert.False(lots[0].Dashed);
            Assert.Equal(Fill.Solid, lots[0].Fill);
            Assert.Equal("lot", Of(scene)[0].Part);
        }
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Sc1_the_body_stands_on_the_lot_moved_in_by_a_quarter_tile(string stage, int done, int remaining)
    {
        var scene = Build(stage, "Planned", done, remaining);
        var body = Body(0);

        var foot = Of(scene).OfType<PolygonPrimitive>()
            .Where(p => p.Part is "floor_solid" or "floor_tentative" or "floor_outline" or "blueprint" or "floor_hologram")
            .SelectMany(p => p.Points).ToList();
        Assert.NotEmpty(foot);
        Assert.Equal(body[3].X, foot.Min(p => p.X));
        Assert.Equal(body[1].X, foot.Max(p => p.X));
        Assert.Equal(body[2].Y, foot.Max(p => p.Y));
        Assert.Contains(body[3], foot);
        Assert.Contains(body[2], foot);
        Assert.Contains(body[1], foot);
    }

    [Fact]
    public void Sc1_the_body_corners_are_16_px_in_along_x_and_8_px_in_along_y()
    {
        var lot = Diamond(0);
        var blueprint = Polygons(Build("blueprint", "Draft", 0, 0), "blueprint").Single().Points.ToArray();

        Assert.Equal(lot[3].X + 16, blueprint[3].X);
        Assert.Equal(lot[1].X - 16, blueprint[1].X);
        Assert.Equal(lot[0].Y + 8, blueprint[0].Y);
        Assert.Equal(lot[2].Y - 8, blueprint[2].Y);
        Assert.Equal(Body(0), blueprint);
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Sc1_no_body_primitive_reaches_outside_the_inset_diamond(string stage, int done, int remaining)
    {
        var scene = Build(stage, "Planned", done, remaining);
        var body = Body(0);

        var points = Of(scene).Where(p => BodyParts.Contains(p.Part)).SelectMany(Points).ToList();
        Assert.NotEmpty(points);
        Assert.All(points, p =>
        {
            Assert.InRange(p.X, body[3].X, body[1].X);
            Assert.True(p.Y <= body[2].Y, $"{p} lies below the body's bottom corner");
        });
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Sc1_the_roof_is_the_body_diamond_at_the_building_height(string stage, int done, int remaining)
    {
        var scene = Build(stage, "Draft", done, remaining);
        var roof = Polygons(scene, "roof");
        if (roof.Count == 0)
        {
            return;
        }

        var height = Body(0)[3].Y - roof[0].Points[3].Y;
        Assert.Equal(Body(height), roof[0].Points.ToArray());
    }

    [Fact]
    public void Sc4_the_stakes_stand_on_the_lot_corners_and_the_grid_lies_inside_the_inset_blueprint()
    {
        var scene = Build("blueprint", "Planned", 0, 0);

        Assert.Equal(Diamond(0).OrderBy(p => p.X).ThenBy(p => p.Y), Lines(scene, "stake").Select(s => s.From).OrderBy(p => p.X).ThenBy(p => p.Y));
        var body = Body(0);
        var grid = Lines(scene, "blueprint_grid");
        Assert.Equal(4, grid.Count);
        Assert.All(grid.SelectMany(l => new[] { l.From, l.To }), p => Assert.True(Inside(body, p), $"{p} is outside the inset blueprint"));
    }

    /// <summary>Inside or on the edge of a convex polygon.</summary>
    internal static bool Inside(IReadOnlyList<Point2> polygon, Point2 p)
    {
        bool positive = false, negative = false;
        for (var i = 0; i < polygon.Count; i++)
        {
            var (a, b) = (polygon[i], polygon[(i + 1) % polygon.Count]);
            var cross = ((long)(b.X - a.X) * (p.Y - a.Y)) - ((long)(b.Y - a.Y) * (p.X - a.X));
            positive |= cross > 0;
            negative |= cross < 0;
        }

        return !(positive && negative);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(8)]
    [InlineData(40)]
    public void Sc2_neighbors_leave_one_and_a_half_tiles_of_bare_ground_between_bodies_and_never_overlap(int count)
    {
        var view = ColonyView.Empty with { Features = [.. Enumerable.Range(0, count).Select(i => Feature("blueprint", "Draft", 0, 0, id: $"{i:000}-f", number: i))] };
        var scene = SceneBuilder.Build(view, []);

        var bodies = Enumerable.Range(0, count)
            .Select(i => Polygons(scene, "blueprint", $"building:{i:000}-f").Single().Points.Select(Quarter).ToList())
            .Select(q => (MinX: q.Min(p => p.X), MaxX: q.Max(p => p.X), MinY: q.Min(p => p.Y), MaxY: q.Max(p => p.Y)))
            .ToList();
        Assert.All(bodies, b => Assert.Equal((6, 6), (b.MaxX - b.MinX, b.MaxY - b.MinY)));
        for (var i = 0; i < count; i++)
        {
            if (i % Layout.MinBuildingsPerRow < Layout.MinBuildingsPerRow - 1 && i + 1 < count)
            {
                Assert.Equal(6, bodies[i + 1].MinX - bodies[i].MaxX);
            }

            if (i + Layout.MinBuildingsPerRow < count)
            {
                Assert.Equal(6, bodies[i + Layout.MinBuildingsPerRow].MinY - bodies[i].MaxY);
            }

            for (var j = i + 1; j < count; j++)
            {
                var apart = bodies[i].MaxX <= bodies[j].MinX || bodies[j].MaxX <= bodies[i].MinX || bodies[i].MaxY <= bodies[j].MinY || bodies[j].MaxY <= bodies[i].MinY;
                Assert.True(apart, $"bodies {i} and {j} overlap");
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(40)]
    public void T046_every_body_sits_inside_its_lot_and_no_lot_touches_the_farm_offices_center_houses_or_alien_sites(int count)
    {
        var others = new List<(string Name, Tile Tile, int SizeX, int SizeY)>
        {
            ("farm", Layout.FarmTile, Layout.FarmWidth, Layout.FarmDepth(count)),
            ("audit office", Layout.WorkplaceTile("audit-office")!.Value, Layout.WorkplaceSize, Layout.WorkplaceSize),
            ("review office", Layout.WorkplaceTile("review-office")!.Value, Layout.WorkplaceSize, Layout.WorkplaceSize),
            ("colony center", Layout.ColonyCenterTile, Layout.ColonyCenterSize, Layout.ColonyCenterSize),
        };
        others.AddRange(Enumerable.Range(0, 8).Select(i => ($"house {i}", Layout.HouseTile(i), 1, 2)));
        others.AddRange(Enumerable.Range(0, Layout.MaxAlienSites).Select(i => ($"alien site {i}", Layout.AlienSiteTile(i), Layout.AlienSiteSize, Layout.AlienSiteSize)));

        for (var i = 0; i < count; i++)
        {
            var tile = Layout.BuildingTile(i);
            var lot = new[] { Layout.Project(tile.X, tile.Y), Layout.Project(tile.X + 2, tile.Y), Layout.Project(tile.X + 2, tile.Y + 2), Layout.Project(tile.X, tile.Y + 2) };
            Assert.All(Layout.BuildingBody(tile), corner => Assert.True(Inside(lot, corner)));
            foreach (var (name, at, sizeX, sizeY) in others)
            {
                var apart = tile.X + 2 <= at.X || at.X + sizeX <= tile.X || tile.Y + 2 <= at.Y || at.Y + sizeY <= tile.Y;
                Assert.True(apart, $"the lot of building {i} overlaps the {name}");
            }
        }
    }

    [Fact]
    public void T047_the_sample_sheet_buildings_stand_on_lots()
    {
        var sheet = SampleSheet.Build(["building"]);

        var buildings = sheet.Primitives.Where(p => p.Kind == "building").GroupBy(p => p.ObjectId).ToList();
        Assert.NotEmpty(buildings);
        Assert.All(buildings, b => Assert.Equal("lot", b.First().Part));
    }

    [Fact]
    public void The_quarter_tile_projection_is_whole_pixels_16_by_8_per_quarter()
    {
        Assert.Equal(1, Layout.BuildingInset);
        Assert.Equal(Layout.Project(3, 8), Layout.ProjectQuarter(12, 32));
        Assert.Equal(new Point2(Layout.Project(3, 8).X + 8, Layout.Project(3, 8).Y + 4), Layout.ProjectQuarter(13, 32));
        Assert.Equal(Body(0), Layout.BuildingBody(Layout.BuildingTile(0)));
        Assert.Equal(Body(12), Layout.BuildingBody(Layout.BuildingTile(0), 12));
    }

    /// <summary>A ground point in quarter tiles.</summary>
    private static (int X, int Y) Quarter(Point2 p)
    {
        var diff = (p.X - Layout.OriginX) / 8;
        var sum = (p.Y - Layout.OriginY) / 4;
        return ((sum + diff) / 2, (sum - diff) / 2);
    }

    private static IEnumerable<Point2> Points(Primitive p) => p switch
    {
        PolygonPrimitive polygon => polygon.Points,
        LinePrimitive line => [line.From, line.To],
        _ => [],
    };
}
