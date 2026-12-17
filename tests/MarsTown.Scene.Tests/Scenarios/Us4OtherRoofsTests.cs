using static MarsTown.Scene.Tests.CutawayFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 4 sc.5 (T065; FR-022): the house with a sleeper and the occupied office open the same way as a
/// building (back walls, floor, cut edge; no front wall, door or roof); the colony center already conforms.
/// </summary>
public class Us4OtherRoofsTests
{
    private const int HouseWall = 20;
    private const int OfficeHeight = 36;

    internal static AgentView Sleeper(string name = "Hodor") =>
        new(name, "house:" + name.ToLowerInvariant(), null) { Presence = [new PresenceView("sleeping", "sleeping", null, false, null, null)] };

    internal static AgentView AtOffice(string name, string type) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [type], Presence = [new PresenceView("working", "working", type, true, null, null)] };

    internal static AgentView Lists(string name, string type) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [type] };

    internal static Scene Build(params AgentView[] agents) => SceneBuilder.Build(ColonyView.Empty with { Agents = agents }, []);

    private static Point2[] HouseDiamond(int lift)
    {
        var t = Layout.HouseTile(0);
        return [.. new[] { Layout.Project(t.X, t.Y), Layout.Project(t.X + 1, t.Y), Layout.Project(t.X + 1, t.Y + 1), Layout.Project(t.X, t.Y + 1) }.Select(p => p with { Y = p.Y - lift })];
    }

    [Fact]
    public void A_house_with_a_sleeper_draws_two_back_walls_its_floor_on_the_ground_and_the_cut_edge_at_the_eaves()
    {
        var scene = Build(Sleeper());

        var walls = Polygons(scene, "house:hodor", "back_wall");
        Assert.Equal(2, walls.Count);
        var ground = HouseDiamond(0);
        Assert.Equal(Face(ground[3], ground[0], 0, HouseWall), walls[0].Points.ToArray());
        Assert.Equal(Face(ground[0], ground[1], 0, HouseWall), walls[1].Points.ToArray());
        Assert.Equal(ground, Polygons(scene, "house:hodor", "house_floor").Single().Points.ToArray());
        Assert.Equal(HouseDiamond(HouseWall), Polygons(scene, "house:hodor", "cutaway").Single().Points.ToArray());
        Assert.DoesNotContain(Parts(scene, "house:hodor"), p => p is "wall" or "door" or "roof");
    }

    [Fact]
    public void An_empty_house_an_unreadable_house_and_Picards_house_are_drawn_as_before()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with
        {
            Agents = [new AgentView("Hodor", "house:hodor", null), new AgentView("Picard", "house:picard", null), new AgentView("X", "house:x", null) { Presence = [new PresenceView("sleeping", "sleeping", null, false, null, null)] }],
            Warnings = [new WarningView("agent-name-missing", "x.md", "no name")],
        }, []);

        Assert.Contains("unreadable_mark", Parts(scene, "house:x"));
        Assert.Equal(["wall", "wall", "door", "roof", "roof", "roof", "roof"], Parts(scene, "house:hodor"));
        Assert.Equal(["wall", "wall", "door", "roof", "roof", "roof", "roof"], Parts(scene, "house:picard"));
        Assert.Equal("e73cacc27a4a2f4e", Hash(scene, "house:hodor"));
        Assert.Equal("56f9e0ade97e5492", Hash(scene, "house:x"));
    }

    [Fact]
    public void An_occupied_box_office_draws_two_back_walls_its_floor_windows_on_the_back_and_the_cut_edge()
    {
        var scene = Build(AtOffice("Scrooge", "audit-office"));
        const string id = "workplace:audit-office";

        var walls = Polygons(scene, id, "back_wall");
        Assert.Equal(2, walls.Count);
        var tile = Layout.WorkplaceTile("audit-office")!.Value;
        var ground = new[] { Layout.Project(tile.X, tile.Y), Layout.Project(tile.X + 2, tile.Y), Layout.Project(tile.X + 2, tile.Y + 2), Layout.Project(tile.X, tile.Y + 2) };
        Assert.Equal(Face(ground[3], ground[0], 0, OfficeHeight), walls[0].Points.ToArray());
        Assert.Equal(Face(ground[0], ground[1], 0, OfficeHeight), walls[1].Points.ToArray());
        Assert.Equal(ground, Polygons(scene, id, "office_floor").Single().Points.ToArray());
        Assert.Single(Polygons(scene, id, "cutaway"));
        var windows = Polygons(scene, id, "office_window");
        Assert.Equal(4, windows.Count);
        Assert.All(windows.SelectMany(w => w.Points), p => Assert.Contains(walls, w => Inside(w.Points, p)));
        Assert.DoesNotContain(Parts(scene, id), p => p is "office_wall" or "office_roof");
    }

    [Fact]
    public void An_occupied_hexagon_office_draws_its_three_far_faces()
    {
        var scene = Build(AtOffice("Xavier", "review-office"));
        const string id = "workplace:review-office";

        var floor = Polygons(scene, id, "office_floor").Single().Points;
        Assert.Equal(6, floor.Count);
        var walls = Polygons(scene, id, "back_wall");
        Assert.Equal(3, walls.Count);
        var faces = BackFaces(floor);
        Assert.Equal(3, faces.Count);
        Assert.Equal(faces.Select(f => Face(f.From, f.To, 0, OfficeHeight)), walls.Select(w => w.Points.ToArray()));
        Assert.Equal((floor[3], floor[4]), faces[0]);
        Assert.Single(Polygons(scene, id, "cutaway"));
        Assert.Equal(3, Polygons(scene, id, "office_window").Count);
        Assert.DoesNotContain(Parts(scene, id), p => p is "office_wall" or "office_roof");
    }

    [Fact]
    public void A_vacant_office_is_drawn_as_before()
    {
        var scene = Build(Lists("Scrooge", "audit-office"), Lists("Xavier", "review-office"));

        Assert.Equal("79ad359b69db2fd2", Hash(scene, "workplace:audit-office"));
        Assert.Equal("49cb4a7d198f5071", Hash(scene, "workplace:review-office"));
    }

    [Fact]
    public void The_colony_center_with_someone_inside_conforms_and_without_anyone_keeps_its_roof()
    {
        var inside = Build(new AgentView("Picard", "house:picard", null) { Presence = [new PresenceView("working", "working", "colony-center", true, null, null)] });
        var parts = Parts(inside, "colony-center");

        Assert.Contains("plaza", parts);
        Assert.Equal(2, parts.Count(p => p == "back_wall"));
        Assert.Contains("cutaway", parts);
        Assert.DoesNotContain("roof", parts);
        Assert.Equal("d4a3491697770679", Hash(Build(new AgentView("Picard", "house:picard", null)), "colony-center"));
    }
}
