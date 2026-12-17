using static MarsTown.Scene.Tests.CutawayFixture;
using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 4 sc.3, FR-023, SC-013 (T082): the inner faces of a cutaway are pale warm panels with a 4 px
/// baseboard and a 2 px trim, whatever the stage color; the outside keeps its colors; with nobody inside no interior color
/// is drawn. The same for a house, the box and hexagon offices and the colony center.
/// </summary>
public class Us4InteriorLookTests
{
    public static TheoryData<string, int, int, int?> Stages => new()
    {
        { "annotated-hologram", 0, 8, null },
        { "solid", 2, 6, 4 },
        { "solid", 4, 6, null },
        { "solid", 10, 0, null },
        { "solid", 10, 30, null },
    };

    [Fact]
    public void The_interior_palette_is_the_amendments_hex_values()
    {
        Assert.Equal(new Rgba(0xD8, 0xC4, 0xA0), Palette.InteriorPanelLeft);
        Assert.Equal(new Rgba(0xC4, 0xB0, 0x8C), Palette.InteriorPanelRight);
        Assert.Equal(new Rgba(0x6B, 0x5A, 0x40), Palette.InteriorEdge);
        Assert.Equal(new Rgba(0x5A, 0x46, 0x32), Palette.InteriorBaseboard);
        Assert.Equal(new Rgba(0xF3, 0xEA, 0xD6), Palette.InteriorTrim);
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Every_back_wall_is_a_panel_by_face_and_outline_floors_are_trim_edged(string stage, int done, int remaining, int? tentative)
    {
        var scene = Build(stage, "Draft", done, remaining, tentative, ByPlace);
        var body = Body(0);

        var walls = FeatureFixture.Polygons(scene, "back_wall");
        Assert.NotEmpty(walls);
        Assert.All(walls, w =>
        {
            var left = w.Points[0].X == body[3].X;
            if (w.Fill == Fill.Outline)
            {
                Assert.Equal((Palette.InteriorTrim, Palette.InteriorTrim), (w.Color, w.OutlineColor));
            }
            else
            {
                Assert.Equal(left ? Palette.InteriorPanelLeft : Palette.InteriorPanelRight, w.Color);
                Assert.Equal(Palette.InteriorEdge, w.OutlineColor);
            }
        });
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void No_back_wall_color_is_near_any_outer_wall_color_at_any_stage(string stage, int done, int remaining, int? tentative)
    {
        var outer = Stages.SelectMany(s => Of(Build((string)s[0], "Draft", (int)s[1], (int)s[2], (int?)s[3])).OfType<PolygonPrimitive>())
            .Where(p => p.Part is "floor_solid" or "floor_tentative" or "floor_outline" or "roof")
            .SelectMany(p => new[] { p.Color, p.OutlineColor }).ToHashSet();
        var walls = FeatureFixture.Polygons(Build(stage, "Draft", done, remaining, tentative, ByPlace), "back_wall");

        Assert.All(walls.Select(w => w.Fill == Fill.Outline ? w.OutlineColor : w.Color), c =>
            Assert.All(outer, o => Assert.True(Math.Abs(c.R - o.R) + Math.Abs(c.G - o.G) + Math.Abs(c.B - o.B) > 60, $"{c} is within 60 of {o}")));
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Each_back_face_has_one_4_px_baseboard_on_the_floor_and_one_2_px_trim_at_the_top(string stage, int done, int remaining, int? tentative)
    {
        var scene = Build(stage, "Draft", done, remaining, tentative, ByPlace);
        var height = FeatureFixture.Polygons(scene, "back_wall").SelectMany(w => w.Points).Max(p => p.Y) - FeatureFixture.Polygons(scene, "back_wall").SelectMany(w => w.Points).Min(p => p.Y) - (Body(0)[3].Y - Body(0)[0].Y);
        var body = Body(0);

        AssertStrips(scene, Id, [(body[3], body[0]), (body[0], body[1])], height);
    }

    [Fact]
    public void The_windows_keep_their_yellow_with_an_interior_edge_and_the_back_floor_lines_are_faint_interior_edge()
    {
        var scene = Build("solid", "Draft", 10, 0, null, ByPlace);

        Assert.All(FeatureFixture.Polygons(scene, "window"), w => Assert.Equal((Palette.Window, Palette.InteriorEdge), (w.Color, w.OutlineColor)));
        var lines = Lines(scene, "floor_line");
        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.Equal(Palette.InteriorEdge with { A = 0x66 }, l.Color));
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void With_nobody_inside_no_interior_color_appears_in_the_scene(string stage, int done, int remaining, int? tentative)
    {
        var scene = Build(stage, "Draft", done, remaining, tentative, new AgentView("Hodor", "house:hodor", null), new AgentView("Picard", "house:picard", null));

        Assert.DoesNotContain(scene.Primitives, p => Colors(p).Any(InteriorColors.Contains));
    }

    [Fact]
    public void A_house_with_a_sleeper_has_panel_back_walls_with_baseboard_and_trim()
    {
        var scene = Us4OtherRoofsTests.Build(Us4OtherRoofsTests.Sleeper());
        var t = Layout.HouseTile(0);

        AssertPanels(scene, "house:hodor", 2);
        AssertStrips(scene, "house:hodor", [(Layout.Project(t.X, t.Y + 1), Layout.Project(t.X, t.Y)), (Layout.Project(t.X, t.Y), Layout.Project(t.X + 1, t.Y))], 20);
    }

    [Fact]
    public void The_box_office_has_panel_back_walls_with_baseboard_and_trim()
    {
        var scene = Us4OtherRoofsTests.Build(Us4OtherRoofsTests.AtOffice("Scrooge", "audit-office"));
        var t = Layout.WorkplaceTile("audit-office")!.Value;

        AssertPanels(scene, "workplace:audit-office", 2);
        AssertStrips(scene, "workplace:audit-office", [(Layout.Project(t.X, t.Y + 2), Layout.Project(t.X, t.Y)), (Layout.Project(t.X, t.Y), Layout.Project(t.X + 2, t.Y))], 36);
        Assert.All(FeatureFixture.Polygons(scene, "office_window", "workplace:audit-office"), w => Assert.Equal((Palette.Window, Palette.InteriorEdge), (w.Color, w.OutlineColor)));
    }

    [Fact]
    public void The_hexagon_office_has_three_panel_faces_the_middle_one_left_with_three_baseboards_and_trims()
    {
        var scene = Us4OtherRoofsTests.Build(Us4OtherRoofsTests.AtOffice("Xavier", "review-office"));
        const string id = "workplace:review-office";

        var walls = FeatureFixture.Polygons(scene, "back_wall", id);
        Assert.Equal([Palette.InteriorPanelLeft, Palette.InteriorPanelLeft, Palette.InteriorPanelRight], walls.Select(w => w.Color));
        var floor = FeatureFixture.Polygons(scene, "office_floor", id).Single().Points;
        AssertStrips(scene, id, BackFaces(floor), 36);
    }

    [Fact]
    public void The_colony_center_with_someone_inside_has_18_px_panel_back_walls_and_its_plaza_and_cut_edge_unchanged()
    {
        var picard = new AgentView("Picard", "house:picard", null) { Presence = [new PresenceView("working", "working", "colony-center", true, null, null)] };
        var scene = Us4OtherRoofsTests.Build(picard);
        var t = Layout.ColonyCenterTile;

        AssertPanels(scene, "colony-center", 2);
        AssertStrips(scene, "colony-center", [(Layout.Project(t.X, t.Y + 2), Layout.Project(t.X, t.Y)), (Layout.Project(t.X, t.Y), Layout.Project(t.X + 2, t.Y))], 18);
        Assert.Equal(Palette.Plaza, FeatureFixture.Polygons(scene, "plaza", "colony-center").Single().Color);
        Assert.Equal(Palette.Cutaway, FeatureFixture.Polygons(scene, "cutaway", "colony-center").Single().OutlineColor);
    }

    private static void AssertPanels(Scene scene, string id, int count)
    {
        var walls = FeatureFixture.Polygons(scene, "back_wall", id);
        Assert.Equal(count, walls.Count);
        Assert.Equal([Palette.InteriorPanelLeft, Palette.InteriorPanelRight], walls.Select(w => w.Color));
        Assert.All(walls, w => Assert.Equal(Palette.InteriorEdge, w.OutlineColor));
    }

    /// <summary>One 4 px baseboard on each face's ground edge and one 2 px trim under each face's top edge, <paramref name="height"/> px up.</summary>
    private static void AssertStrips(Scene scene, string id, List<(Point2 From, Point2 To)> faces, int height)
    {
        var baseboards = FeatureFixture.Polygons(scene, "back_baseboard", id);
        var trims = FeatureFixture.Polygons(scene, "back_trim", id);
        Assert.Equal(faces.Select(f => Face(f.From, f.To, 0, 4)), baseboards.Select(b => b.Points.ToArray()));
        Assert.Equal(faces.Select(f => Face(f.From, f.To, height - 2, 2)), trims.Select(b => b.Points.ToArray()));
        Assert.All(baseboards, b => Assert.Equal(Palette.InteriorBaseboard, b.Color));
        Assert.All(trims, b => Assert.Equal(Palette.InteriorTrim, b.Color));
    }

    private static IEnumerable<Rgba> Colors(Primitive p) => p switch
    {
        PolygonPrimitive polygon => [polygon.Color, polygon.OutlineColor],
        LinePrimitive line => [line.Color],
        TextPrimitive text => [text.Color],
        _ => [],
    };
}
