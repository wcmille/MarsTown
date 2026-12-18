using static MarsTown.Scene.Tests.CutawayFixture;
using static MarsTown.Scene.Tests.FeatureFixture;
using Parts = MarsTown.Scene.Tests.CutawayFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 4 sc.3, sc.4, sc.7 (T064; FR-021, SC-005, SC-012): an occupied feature building draws its back
/// walls, the interior floor and the dashed cut edge; no front wall and no roof. Replaces the file planned by T019.
/// </summary>
public class Us4RealCutawayTests
{
    /// <summary>Stage, done, remaining, tentative done, and the floor kinds (bottom up, in floors) the building has.</summary>
    public static TheoryData<string, int, int, int?> Cases => new()
    {
        { "annotated-hologram", 0, 8, null },
        { "solid", 4, 6, null },
        { "solid", 10, 0, null },
        { "solid", 2, 6, 4 },
        { "solid", 10, 30, null },
    };

    public static TheoryData<string, int, int, int?, bool> CasesBothWays()
    {
        var data = new TheoryData<string, int, int, int?, bool>();
        foreach (var row in Cases)
        {
            data.Add((string)row[0], (int)row[1], (int)row[2], (int?)row[3], true);
            data.Add((string)row[0], (int)row[1], (int)row[2], (int?)row[3], false);
        }

        return data;
    }

    private static Scene Inside(string stage, int done, int remaining, int? tentative, bool byPlace = true) =>
        Build(stage, "Draft", done, remaining, tentative, byPlace ? ByPlace : ByPresence);

    /// <summary>The building's height: the roof of the same building with nobody inside.</summary>
    private static int Height(string stage, int done, int remaining, int? tentative)
    {
        var closed = Build(stage, "Draft", done, remaining, tentative);
        return Body(0)[3].Y - FeatureFixture.Polygons(closed, "roof").Single().Points[3].Y;
    }

    [Theory]
    [MemberData(nameof(CasesBothWays))]
    public void Sc3_the_back_walls_rise_on_the_two_back_edges_to_the_building_height_per_floor_kind(string stage, int done, int remaining, int? tentative, bool byPlace)
    {
        var scene = Inside(stage, done, remaining, tentative, byPlace);
        var height = Height(stage, done, remaining, tentative);
        var closed = Build(stage, "Draft", done, remaining, tentative);
        var kinds = new[] { "floor_solid", "floor_tentative", "floor_outline" }.Count(k => FeatureFixture.Polygons(closed, k).Count > 0);

        var walls = FeatureFixture.Polygons(scene, "back_wall");
        Assert.Equal(2 * kinds, walls.Count);
        var body = Body(0);
        var faces = new[] { (body[3], body[0]), (body[0], body[1]) };
        Assert.All(walls, w => Assert.Contains(faces, f => w.Points[0].X == f.Item1.X && w.Points[1].X == f.Item2.X && w.Points[0].X == w.Points[3].X && w.Points[1].X == w.Points[2].X));
        Assert.Equal(body[0].Y - height, walls.SelectMany(w => w.Points).Min(p => p.Y));
        Assert.Equal(body[3].Y, walls.SelectMany(w => w.Points).Where(p => p.X == body[3].X).Max(p => p.Y));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Sc3_the_floor_kinds_keep_their_fill_and_dash_on_the_back_walls(string stage, int done, int remaining, int? tentative)
    {
        var closed = Build(stage, "Draft", done, remaining, tentative);
        var open = Inside(stage, done, remaining, tentative);

        int Two(string part) => FeatureFixture.Polygons(closed, part).Count > 0 ? 2 : 0;
        var walls = FeatureFixture.Polygons(open, "back_wall");

        Assert.Equal(Two("floor_solid"), walls.Count(w => w.Fill == Fill.Solid && !w.Dashed));
        Assert.Equal(Two("floor_tentative"), walls.Count(w => w.Dashed));
        Assert.Equal(Two("floor_outline"), walls.Count(w => w.Fill == Fill.Outline && !w.Dashed));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Sc3_the_interior_floor_is_the_body_diamond_and_the_cut_edge_is_the_dashed_roof_diamond(string stage, int done, int remaining, int? tentative)
    {
        var scene = Inside(stage, done, remaining, tentative);
        var height = Height(stage, done, remaining, tentative);

        Assert.Equal(Body(0), FeatureFixture.Polygons(scene, "cutaway_floor").Single().Points.ToArray());
        var cut = FeatureFixture.Polygons(scene, "cutaway").Single();
        Assert.Equal(Body(height), cut.Points.ToArray());
        Assert.True(cut.Dashed);
        Assert.Equal(Fill.Outline, cut.Fill);
        Assert.Equal(Palette.Cutaway, cut.OutlineColor);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Sc3_no_front_wall_or_roof_part_and_the_floor_lines_lie_on_the_back_edges(string stage, int done, int remaining, int? tentative)
    {
        var scene = Inside(stage, done, remaining, tentative);

        Assert.DoesNotContain(FeatureFixture.Parts(scene), p => FrontParts.Contains(p));
        var lines = Lines(scene, "floor_line");
        Assert.Equal(Lines(Build(stage, "Draft", done, remaining, tentative), "floor_line").Count, lines.Count);
        Assert.All(lines, l =>
        {
            var at = Body(Body(0)[3].Y - Math.Max(l.From.Y, l.To.Y));
            Assert.True((l.From, l.To) == (at[3], at[0]) || (l.From, l.To) == (at[0], at[1]), $"{l.From}-{l.To} is not a back edge");
        });

        // No polygon but the floor, the lot and the cut edge has a point on the front corner's vertical below the back
        // corner: that is where the two front walls met.
        var front = Body(0)[2].X;
        Assert.DoesNotContain(
            Of(scene).OfType<PolygonPrimitive>().Where(p => p.Part is not ("cutaway" or "cutaway_floor" or "lot" or "stale_mark")),
            p => p.Points.Any(q => q.X == front && q.Y > Body(0)[0].Y));
    }

    [Fact]
    public void Sc4_a_finished_building_puts_its_windows_on_the_back_walls_and_its_flag_on_the_back_top_corner()
    {
        var scene = Inside("solid", 10, 0, null);
        var height = Height("solid", 10, 0, null);

        var windows = FeatureFixture.Polygons(scene, "window");
        Assert.Equal(4, windows.Count);
        var walls = FeatureFixture.Polygons(scene, "back_wall");
        Assert.All(windows.SelectMany(w => w.Points), p => Assert.Contains(walls, w => CutawayFixture.Inside(w.Points, p)));
        Assert.All(windows, w => Assert.True(w.Points.All(p => p.Y < Body(0)[3].Y), "a window lies on a back wall, above the left corner"));
        Assert.Equal(Body(height)[0], Lines(scene, "roof_flag_pole").Single().From);
    }

    [Fact]
    public void Sc4_a_finished_building_with_nobody_inside_keeps_its_windows_on_the_front_walls_and_its_flag_on_the_roof()
    {
        var scene = Build("solid", "Draft", 10, 0);

        Assert.All(FeatureFixture.Polygons(scene, "window").SelectMany(w => w.Points), p => Assert.True(p.Y > Body(40)[3].Y, "front windows hang below the roof's left corner"));
        var roof = FeatureFixture.Polygons(scene, "roof").Single().Points;
        // 012 FR-024: the number is painted on the roof's middle, so the flag stands on the back top corner.
        Assert.Equal(roof.MinBy(p => p.Y), Lines(scene, "roof_flag_pole").Single().From);
    }

    /// <summary>Characterization: the building with nobody inside (hash of its primitives as SceneText writes them), retaken for 004 FR-028 (bars on hover only).</summary>
    [Theory]
    [InlineData("annotated-hologram", 0, 8, null, "17164868898fa32c")]
    [InlineData("solid", 4, 6, null, "c063b18b7f04dedf")]
    [InlineData("solid", 10, 0, null, "b252b1ee6f12eed8")] // 012 FR-024: the flag moved off the numbered roof
    [InlineData("solid", 2, 6, 4, "bffd81b2e8631255")]
    [InlineData("solid", 10, 30, null, "52d949ecfe48d839")]
    public void With_nobody_inside_the_building_is_drawn_as_before(string stage, int done, int remaining, int? tentative, string hash)
    {
        // Without the roof number of 012 FR-024, which came later.
        var scene = Build(stage, "Draft", done, remaining, tentative);
        var before = scene with { Primitives = [.. scene.Primitives.Where(p => p.Part is not ("roof_panel" or "roof_number"))] };
        Assert.Equal(hash, Hash(before, Id));
    }

    [Theory]
    [InlineData("blueprint")]
    [InlineData("hologram")]
    public void Sc7_a_blueprint_or_hologram_with_an_agent_has_no_cutaway_of_any_kind(string stage)
    {
        var parts = FeatureFixture.Parts(Build(stage, "Draft", 0, 0, null, ByPlace));

        Assert.DoesNotContain(parts, p => p is "back_wall" or "cutaway_floor" or "cutaway" or "back_baseboard" or "back_trim");
    }

    [Fact]
    public void Two_buildings_and_one_agent_cut_away_only_one()
    {
        var view = ColonyView.Empty with { Features = [Feature("solid", "Draft", 4, 6), Feature("solid", "Draft", 4, 6, id: "002-b", number: 2)], Agents = [ByPlace] };
        var scene = SceneBuilder.Build(view, []);

        Assert.Contains("back_wall", Parts.Parts(scene, Id));
        Assert.DoesNotContain("back_wall", Parts.Parts(scene, "building:002-b"));
        Assert.Contains("roof", Parts.Parts(scene, "building:002-b"));
        Assert.Contains("floor_solid", Parts.Parts(scene, "building:002-b"));
    }
}
