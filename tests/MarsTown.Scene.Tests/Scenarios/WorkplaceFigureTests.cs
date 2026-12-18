namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Feature 014 T026, T028, T053 (workplaces.png panels 2a, 2c, 5): agents stand at the offices, Wrights on farm tiles
/// in worktree-path order, and Scrooge at a feature's building as Hodor does.
/// </summary>
public sealed class WorkplaceFigureTests
{
    private const string Started = "2026-12-16T10:00:00.000Z";
    private const string Ends = "2026-12-16T10:00:10.000Z";
    private const string Halfway = "2026-12-16T10:00:05.000Z";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    private static PresenceView Working(string place, string? path = null, string? label = null) =>
        new("working", "welding", place, false, null, label) { WorktreePath = path };

    private static PresenceView Walking(string from, string to, string? path = null) =>
        new("walking", "walking", to.StartsWith("house:", StringComparison.Ordinal) ? null : to, false, new WalkView(from, to, Started, Ends), null) { WorktreePath = path };

    private static PresenceView Sleeping() => new("sleeping", "sleeping", null, false, null, null);

    private static AgentView Agent(string name, string[] types, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [.. types], Presence = [.. rows] };

    private static Scene Build(params AgentView[] agents) =>
        SceneBuilder.Build(ColonyView.Empty with { Features = [A], Agents = agents, PresenceAt = Halfway });

    private static Point2 Feet(Scene scene, string objectId)
    {
        var body = scene.Primitives.Where(p => p.ObjectId == objectId).OfType<PolygonPrimitive>().First(p => p.Part is "agent" or "agent_lying");
        return body.Part == "agent" ? new Point2(body.Points[0].X + 6, body.Points[0].Y + 15) : new Point2(body.Points[0].X + 8, body.Points[0].Y + 7);
    }

    private static Point2 HouseFeet(int index)
    {
        var house = Layout.HouseTile(index);
        var top = Layout.Project(house.X, house.Y + 1);
        return top with { Y = top.Y + (Layout.TileHeight / 2) };
    }

    private static Point2 OfficeFeet(string type)
    {
        var tile = Layout.WorkplaceTile(type)!.Value;
        return Layout.Project(tile.X + 1, tile.Y + 1);
    }

    private static Point2 FarmFeet(int k)
    {
        var tile = Layout.FarmFigureTile(k);
        var top = Layout.Project(tile.X, tile.Y);
        return top with { Y = top.Y + (Layout.TileHeight / 2) };
    }

    private static Point2 Mid(Point2 a, Point2 b) =>
        new(a.X + (int)Math.Round((b.X - a.X) * 0.5, MidpointRounding.AwayFromZero), a.Y + (int)Math.Round((b.Y - a.Y) * 0.5, MidpointRounding.AwayFromZero));

    [Theory]
    [InlineData("Scrooge", "audit-office")]
    [InlineData("Xavier", "review-office")]
    public void T026_an_agent_working_at_its_office_stands_inside_it_with_the_roof_cut_away_and_the_windows_lit(string name, string type)
    {
        var scene = Build(Agent(name, [type], Working(type)));

        Assert.Equal(OfficeFeet(type), Feet(scene, "agent:" + name.ToLowerInvariant()));
        var office = scene.Primitives.Where(p => p.ObjectId == "workplace:" + type).ToList();
        Assert.Contains(office, p => p.Part == "cutaway");
        Assert.All(office.OfType<PolygonPrimitive>().Where(p => p.Part == "office_window"), w => Assert.Equal(Palette.Window, w.Color));
    }

    [Fact]
    public void T026_a_walk_between_the_house_and_the_office_is_on_the_line_by_the_time()
    {
        var scene = Build(Agent("Scrooge", ["audit-office"], Walking("house:scrooge", "audit-office")));

        Assert.Equal(Mid(HouseFeet(0), OfficeFeet("audit-office")), Feet(scene, "agent:scrooge"));
    }

    [Fact]
    public void T026_a_sleeping_agent_stays_in_its_house_and_the_office_stays_closed()
    {
        var scene = Build(Agent("Xavier", ["review-office"], Sleeping()));

        Assert.True(Presence.SleepingInHouseTests.InsideEaves(0, Feet(scene, "agent:xavier")), "asleep inside the house (005 US7)");
        Assert.DoesNotContain(scene.Primitives, p => p.ObjectId == "workplace:review-office" && p.Part == "cutaway");
    }

    [Fact]
    public void T026_two_rows_at_one_office_both_draw_with_their_labels()
    {
        var scene = Build(Agent("Xavier", ["review-office"], Working("review-office", "C:/a", "Xavier (a)"), Working("review-office", "C:/b", "Xavier (b)")));

        var feet = new[] { "agent:xavier:0", "agent:xavier:1" }.Select(id => Feet(scene, id)).ToList();
        Assert.NotEqual(feet[0], feet[1]); // 005 FR-025: each row has its own spot in the office.
        Assert.All(feet, p => Assert.True(Math.Abs(p.X - OfficeFeet("review-office").X) <= Layout.TileWidth / 2 && Math.Abs(p.Y - OfficeFeet("review-office").Y) <= Layout.TileHeight / 2));
        Assert.Equal(2, scene.Labels.OfType<TextPrimitive>().Count(t => t.Text is "Xavier (a)" or "Xavier (b)"));
    }

    [Fact]
    public void T026_a_row_at_an_office_no_agent_lists_stays_at_the_house()
    {
        var scene = Build(Agent("Scrooge", [], Working("audit-office")));

        Assert.Equal(HouseFeet(0), Feet(scene, "agent:scrooge"));
    }

    [Fact]
    public void T028_one_working_Wright_stands_on_farm_tile_0()
    {
        var scene = Build(Agent("Wright", ["farm"], Working("farm", "C:/w/a")));

        Assert.Equal(FarmFeet(0), Feet(scene, "agent:wright"));
    }

    [Fact]
    public void T028_Wright_rows_take_tiles_in_worktree_path_order_with_no_path_first_whatever_order_they_arrive_in()
    {
        var one = Build(Agent("Wright", ["farm"], Working("farm", "C:/w/b", "Wright (b)"), Working("farm", null, "Wright (none)"), Working("farm", "C:/w/a", "Wright (a)")));

        Assert.Equal([FarmFeet(2), FarmFeet(0), FarmFeet(1)], new[] { "agent:wright:0", "agent:wright:1", "agent:wright:2" }.Select(id => Feet(one, id)));
    }

    [Fact]
    public void T028_a_row_that_ends_moves_the_later_rows_up_one_tile()
    {
        var scene = Build(Agent("Wright", ["farm"], Sleeping(), Working("farm", "C:/w/b", "Wright (b)"), Working("farm", "C:/w/c", "Wright (c)")));

        Assert.Equal([FarmFeet(0), FarmFeet(1)], new[] { "agent:wright:1", "agent:wright:2" }.Select(id => Feet(scene, id)));
    }

    [Fact]
    public void T028_a_walk_to_the_farm_ends_on_the_rows_tile_and_a_sleeping_Wright_stays_home()
    {
        var walking = Build(Agent("Wright", ["farm"], Walking("house:wright", "farm", "C:/w/a")));
        var sleeping = Build(Agent("Wright", ["farm"], Sleeping()));

        Assert.Equal(Mid(HouseFeet(0), FarmFeet(0)), Feet(walking, "agent:wright"));
        Assert.True(Presence.SleepingInHouseTests.InsideEaves(0, Feet(sleeping, "agent:wright")), "asleep inside the house (005 US7)");
    }

    [Fact]
    public void T028_five_Wrights_stand_on_five_different_tiles_with_five_labels_and_no_chip()
    {
        var rows = Enumerable.Range(0, 5).Select(i => Working("farm", $"C:/w/{i}", $"Wright (b{i})")).ToArray();
        var scene = Build(Agent("Wright", ["farm"], rows));

        var feet = Enumerable.Range(0, 5).Select(i => Feet(scene, $"agent:wright:{i}")).ToList();
        Assert.Equal(Enumerable.Range(0, 5).Select(FarmFeet), feet);
        Assert.Equal(5, scene.Labels.OfType<TextPrimitive>().Count(t => t.Text.StartsWith("Wright (b", StringComparison.Ordinal)));
        Assert.DoesNotContain(scene.Primitives.OfType<TextPrimitive>(), t => t.Text.StartsWith('+'));
    }

    [Fact]
    public void T028_with_more_rows_than_tiles_the_order_wraps_and_every_label_draws()
    {
        // One feature, so the farm is FarmDepth(1) deep (008 US5); one row more than its tiles wraps to tile 0.
        var tiles = Layout.FarmWidth * Layout.FarmDepth(1);
        var rows = Enumerable.Range(0, tiles + 1).Select(i => Working("farm", $"C:/w/{i:00}", $"Wright (b{i:00})")).ToArray();
        var scene = Build(Agent("Wright", ["farm"], rows));

        // The wrapped row shares tile 0 with row 0 and stands beside it (005 FR-025).
        var (first, wrapped) = (Feet(scene, "agent:wright:0"), Feet(scene, $"agent:wright:{tiles}"));
        Assert.NotEqual(first, wrapped);
        Assert.Equal(FarmFeet(0), new Point2((first.X + wrapped.X) / 2, (first.Y + wrapped.Y) / 2));
        Assert.Equal(tiles + 1, scene.Labels.OfType<TextPrimitive>().Count(t => t.Text.StartsWith("Wright (b", StringComparison.Ordinal)));
    }

    [Fact]
    public void T028_Wrights_on_the_farm_leave_the_farms_own_primitives_unchanged()
    {
        var farm = new FarmLayer("sol 3", [new FarmMark(FarmMarkKind.Pane, [new UnitPoint(0, 0), new UnitPoint(1, 0), new UnitPoint(1, 1), new UnitPoint(0, 1)], Palette.Done, null)]);
        Scene With(params AgentView[] agents) => SceneBuilder.Build(ColonyView.Empty with { Agents = agents }, [], farm);

        var without = With(Agent("Wright", ["farm"], Sleeping()));
        var with = With(Agent("Wright", ["farm"], Working("farm", "C:/w/a")));

        Assert.Equal(without.Primitives.Where(p => p.ObjectId == "farm"), with.Primitives.Where(p => p.ObjectId == "farm"));
        Assert.Equal(FarmFeet(0), Feet(with, "agent:wright"));
    }

    /// <summary>Five features: two building rows, so the farm is 7 tiles deep (008 US5).</summary>
    private static readonly FeatureView[] Five = [.. Enumerable.Range(1, 5).Select(i => A with { Id = $"10{i}-f", Number = 100 + i })];

    private static Point2 FeetOn(Tile tile)
    {
        var top = Layout.Project(tile.X, tile.Y);
        return top with { Y = top.Y + (Layout.TileHeight / 2) };
    }

    [Fact]
    public void T043_on_the_7_deep_farm_the_seventeenth_Wright_stands_on_the_fifth_row()
    {
        // 008 T043, FR-021: with five buildings the farm has 28 tiles; row 16 takes tile (-3, 8), not tile 0.
        var rows = Enumerable.Range(0, 17).Select(i => Working("farm", $"C:/w/{i:00}", $"Wright (b{i:00})")).ToArray();
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = Five, Agents = [Agent("Wright", ["farm"], rows)], PresenceAt = Halfway });

        Assert.Equal(FeetOn(new Tile(-3, 8)), Feet(scene, "agent:wright:16"));
        Assert.Equal(FarmFeet(15), Feet(scene, "agent:wright:15"));
    }

    [Fact]
    public void T043_Wrights_on_the_7_deep_farm_leave_the_farms_own_primitives_unchanged()
    {
        var farm = new FarmLayer(null, [new FarmMark(FarmMarkKind.Pane, [new UnitPoint(0, 0), new UnitPoint(1, 0), new UnitPoint(1, 1), new UnitPoint(0, 1)], Palette.Done, null)]);
        Scene With(params AgentView[] agents) => SceneBuilder.Build(ColonyView.Empty with { Features = Five, Agents = agents, PresenceAt = Halfway }, [], farm);

        var without = With(Agent("Wright", ["farm"], Sleeping()));
        var with = With(Agent("Wright", ["farm"], Enumerable.Range(0, 20).Select(i => Working("farm", $"C:/w/{i:00}")).ToArray()));

        Assert.Equal(without.Primitives.Where(p => p.ObjectId == "farm"), with.Primitives.Where(p => p.ObjectId == "farm"));
    }

    [Fact]
    public void T053_Scrooge_working_at_a_features_building_stands_at_its_spot_and_Hodor_beside_him_draws_too()
    {
        var site = "construction-site:004-map-ui-shell";
        var scene = Build(
            Agent("Hodor", ["construction-site"], new PresenceView("working", "welding", site, true, null, null)),
            Agent("Scrooge", ["audit-office"], new PresenceView("waiting_for_decision", "standing_with_question_mark", site, true, null, null)));

        var tile = Layout.BuildingTile(0);
        var spot = Layout.Project(tile.X + 1, tile.Y + 1);
        // Both at the building, on their own spots either side of its middle (005 FR-025).
        var (hodor, scrooge) = (Feet(scene, "agent:hodor"), Feet(scene, "agent:scrooge"));
        Assert.NotEqual(hodor, scrooge);
        Assert.Equal(spot, new Point2((hodor.X + scrooge.X) / 2, (hodor.Y + scrooge.Y) / 2));
        Assert.Contains(scene.Primitives, p => p.ObjectId == "building:004-map-ui-shell" && p.Part == "cutaway");
    }

    [Fact]
    public void T053_Scrooge_walks_from_his_house_to_the_building_and_sleeps_at_home()
    {
        var site = "construction-site:004-map-ui-shell";
        var tile = Layout.BuildingTile(0);
        var spot = Layout.Project(tile.X + 1, tile.Y + 1);

        var walking = Build(Agent("Scrooge", ["audit-office"], Walking("house:scrooge", site)));
        var sleeping = Build(Agent("Scrooge", ["audit-office"], Sleeping()));

        Assert.Equal(Mid(HouseFeet(0), spot), Feet(walking, "agent:scrooge"));
        Assert.True(Presence.SleepingInHouseTests.InsideEaves(0, Feet(sleeping, "agent:scrooge")), "asleep inside the house (005 US7)");
    }
}
