namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 009 T025 and T048: the scene reads the <c>aliens</c> section of the colony JSON by site (009
/// contracts/aliens-colony-json.md). Anything malformed, in the section, a site or a shape, drops the whole section:
/// a partial set of sites would move the later sites to the wrong tiles.
/// </summary>
public class AlienSiteReaderTests
{
    private static string Shape(int slot, string state = "open", string posture = "upright") =>
        $$"""{"id":"41-{{slot}}","state":"{{state}}","posture":"{{posture}}","stale":false,"source":"floyd_report","worktree":"C:/repo","branch":"main","slot":{{slot}}}""";

    private static string Site(int index, string shapes = "", int count = 0, string worktree = "C:/repo") =>
        $$"""{"index":{{index}},"worktree":"{{worktree}}","branch":"main","floyd":"at_site","count":{{count}},"open_wounded":{{count}},"stale":false,"shapes":[{{shapes}}]}""";

    private static string Aliens(string sites, int hidden = 0) =>
        $$"""{"count":5,"open_wounded":3,"stale":false,"hidden_sites":{{hidden}},"hidden_open_wounded":{{hidden * 2}},"sites":[{{sites}}],"tracked_tests":[]}""";

    private static string Colony(string aliens) => $$"""{"model_version":1,"features":[],"agents":[],"aliens":{{aliens}}}""";

    [Fact]
    public void The_section_is_read_into_the_sites()
    {
        var view = ColonyReader.Read(Colony(
            """
            {"count":5,"open_wounded":3,"stale":true,"hidden_sites":1,"hidden_open_wounded":2,"extra":"ignored",
             "sites":[
              {"index":0,"worktree":"C:/work/a","branch":"fix-a","floyd":"at_site","count":2,"open_wounded":2,"stale":true,"more":1,
               "shapes":[{"id":"41-0","state":"open","posture":"upright","stale":false,"source":"floyd_report","worktree":"C:/work/a","branch":"fix-a","slot":0,"more":1},
                         {"id":"41-1","state":"wounded","posture":"tilted","stale":true,"source":"failing_test","worktree":"C:/work/a","branch":"fix-a","slot":1}]},
              {"index":1,"worktree":"C:/work/b","branch":"fix-b","floyd":"hunting","count":0,"open_wounded":0,"stale":false,"shapes":[]}],
             "tracked_tests":["N.C.M"]}
            """));

        Assert.Equal(
            new AlienSitesView(5, 3, true,
            [
                new AlienSiteView(0, "C:/work/a", "fix-a", "at_site", 2, 2, true,
                [
                    new AlienShapeView("41-0", "open", "upright", false, "floyd_report", "C:/work/a", "fix-a", 0),
                    new AlienShapeView("41-1", "wounded", "tilted", true, "failing_test", "C:/work/a", "fix-a", 1),
                ]),
                new AlienSiteView(1, "C:/work/b", "fix-b", "hunting", 0, 0, false, []),
            ], 1, 2),
            view.Alien);
    }

    [Fact]
    public void No_section_gives_no_site()
    {
        Assert.Null(ColonyReader.Read("""{"model_version":1,"features":[],"agents":[]}""").Alien);
    }

    [Theory]
    [InlineData("\"not an object\"")]
    [InlineData("[]")]
    [InlineData("""{"count":1,"open_wounded":1}""")]
    [InlineData("""{"count":"one","open_wounded":1,"sites":[]}""")]
    [InlineData("""{"count":1,"open_wounded":1,"sites":"none"}""")]
    [InlineData("""{"count":1,"open_wounded":1,"sites":[7]}""")]
    [InlineData("""{"count":1,"open_wounded":1,"sites":[{"index":0,"floyd":"at_site","count":0,"open_wounded":0,"shapes":[]}]}""")]
    [InlineData("""{"count":1,"open_wounded":1,"sites":[{"index":0,"worktree":"C:/a","count":0,"open_wounded":0,"shapes":[]}]}""")]
    [InlineData("""{"count":1,"open_wounded":1,"sites":[{"index":0,"worktree":"C:/a","floyd":"at_site","count":1,"open_wounded":1,"shapes":[{"id":"41-0","state":"open","posture":"upright"}]}]}""")]
    [InlineData("""{"count":1,"open_wounded":1,"sites":[{"index":0,"worktree":"C:/a","floyd":"at_site","count":1,"open_wounded":1,"shapes":[7]}]}""")]
    public void A_wrong_type_a_missing_field_a_bad_site_or_a_malformed_shape_drops_the_whole_section_and_never_throws(string aliens)
    {
        var view = ColonyReader.Read(Colony(aliens));

        Assert.Null(view.Alien);
        Assert.Equal(1, view.ModelVersion);
    }

    [Fact]
    public void More_than_twelve_shapes_in_a_site_are_cut_to_the_first_twelve_and_its_count_stays()
    {
        var shapes = string.Join(",", Enumerable.Range(0, 15).Select(i => Shape(i)));

        var site = ColonyReader.Read(Colony(Aliens(Site(0, shapes, 20)))).Alien!.Sites[0];

        Assert.Equal(AlienSiteView.MaxShapes, site.Shapes.Count);
        Assert.Equal(Enumerable.Range(0, 12), site.Shapes.Select(s => s.Slot));
        Assert.Equal(20, site.Count);
    }

    [Fact]
    public void More_than_six_sites_are_cut_to_the_first_six()
    {
        var sites = string.Join(",", Enumerable.Range(0, 8).Select(i => Site(i, worktree: $"C:/w{i}")));

        var alien = ColonyReader.Read(Colony(Aliens(sites, hidden: 2))).Alien!;

        Assert.Equal(AlienSitesView.MaxSites, alien.Sites.Count);
        Assert.Equal((2, 4), (alien.HiddenSites, alien.HiddenOpenWounded));
    }

    [Fact]
    public void Missing_stale_and_hidden_counts_and_branch_take_their_defaults()
    {
        var alien = ColonyReader.Read(Colony("""{"count":0,"open_wounded":0,"sites":[{"index":0,"worktree":"C:/a","floyd":"hunting","count":0,"open_wounded":0,"shapes":[]}]}""")).Alien;

        Assert.Equal(new AlienSitesView(0, 0, false, [new AlienSiteView(0, "C:/a", null, "hunting", 0, 0, false, [])], 0, 0), alien);
    }

    [Fact]
    public void A_presence_row_carries_its_worktree_path_and_branch()
    {
        var view = ColonyReader.Read(
            """
            {"model_version":1,"agents":[{"name":"Floyd","house":"house:floyd","presence":[
              {"state":"working","animation":"working","place":"alien-attack-site","worktree_path":"C:/work/a","branch":"fix-a","label":"Floyd (fix-a)"},
              {"state":"sleeping","animation":"sleeping"}]}]}
            """);

        var rows = view.Agents.Single().Presence;
        Assert.Equal(("C:/work/a", "fix-a"), (rows[0].WorktreePath, rows[0].Branch));
        Assert.Equal(((string?)null, (string?)null), (rows[1].WorktreePath, rows[1].Branch));
    }
}
