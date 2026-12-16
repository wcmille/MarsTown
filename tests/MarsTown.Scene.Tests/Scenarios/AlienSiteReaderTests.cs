namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>009 T025: the scene reads the <c>aliens</c> section of the colony JSON (009 contracts/aliens-colony-json.md); bad input gives no site.</summary>
public class AlienSiteReaderTests
{
    private static string Shape(int slot, string state = "open", string posture = "upright") =>
        $$"""{"id":"41-{{slot}}","state":"{{state}}","posture":"{{posture}}","stale":false,"source":"floyd_report","worktree":"C:/repo","branch":"main","slot":{{slot}}}""";

    private static string Colony(string aliens) => $$"""{"model_version":1,"features":[],"agents":[],"aliens":{{aliens}}}""";

    [Fact]
    public void The_section_is_read_into_the_alien_site()
    {
        var view = ColonyReader.Read(Colony(
            """
            {"floyd":"at_site","count":5,"open_wounded":3,"stale":true,"extra":"ignored",
             "shapes":[{"id":"41-0","state":"open","posture":"upright","stale":false,"source":"floyd_report","worktree":"C:/repo","branch":"main","slot":0,"more":1},
                       {"id":"41-1","state":"wounded","posture":"tilted","stale":true,"source":"failing_test","worktree":"C:/repo","branch":"main","slot":1}],
             "tracked_tests":["N.C.M"]}
            """));

        Assert.Equal(
            new AlienSiteView("at_site", 5, 3, true,
            [
                new AlienShapeView("41-0", "open", "upright", false, "floyd_report", "C:/repo", "main", 0),
                new AlienShapeView("41-1", "wounded", "tilted", true, "failing_test", "C:/repo", "main", 1),
            ]),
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
    [InlineData("""{"count":1,"open_wounded":1,"shapes":[]}""")]
    [InlineData("""{"floyd":"at_site","open_wounded":1,"shapes":[]}""")]
    [InlineData("""{"floyd":"at_site","count":"one","open_wounded":1,"shapes":[]}""")]
    [InlineData("""{"floyd":"at_site","count":1,"open_wounded":1,"shapes":"none"}""")]
    [InlineData("""{"floyd":"at_site","count":1,"open_wounded":1,"shapes":[{"id":"41-0","state":"open","posture":"upright"}]}""")]
    [InlineData("""{"floyd":"at_site","count":1,"open_wounded":1,"shapes":[7]}""")]
    public void A_wrong_type_a_missing_field_or_a_malformed_shape_gives_no_site_and_no_exception(string aliens)
    {
        var view = ColonyReader.Read(Colony(aliens));

        Assert.Null(view.Alien);
        Assert.Equal(1, view.ModelVersion);
    }

    [Fact]
    public void More_than_twelve_shapes_are_cut_to_the_first_twelve_and_the_count_stays()
    {
        var shapes = string.Join(",", Enumerable.Range(0, 15).Select(i => Shape(i)));

        var site = ColonyReader.Read(Colony($$"""{"floyd":"at_site","count":20,"open_wounded":20,"stale":false,"shapes":[{{shapes}}]}""")).Alien;

        Assert.NotNull(site);
        Assert.Equal(AlienSiteView.MaxShapes, site.Shapes.Count);
        Assert.Equal(Enumerable.Range(0, 12), site.Shapes.Select(s => s.Slot));
        Assert.Equal(20, site.Count);
    }

    [Fact]
    public void A_missing_stale_flag_is_false()
    {
        var site = ColonyReader.Read(Colony($$"""{"floyd":"hunting","count":0,"open_wounded":0,"shapes":[]}""")).Alien;

        Assert.Equal(new AlienSiteView("hunting", 0, 0, false, []), site);
    }
}
