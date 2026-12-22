namespace MarsTown.Scene.Tests;

/// <summary>017 T012: the scene reads <c>anonymous_presence</c> (017 contracts/colony-anonymous-presence.md).</summary>
public sealed class ColonyReaderAnonymousTests
{
    private const string Row = """
        {"agent":"general-purpose","worktree_path":"C:/r/w1","branch":"b1","state":"walking","animation":"walking","place":"farm",
         "at_house":false,"inside_building":false,
         "walk":{"from":"farm","to":"farm","started_at":"2026-12-22T07:00:00.000Z","ends_at":"2026-12-22T07:00:10.000Z","reason":"arrival","from_file":"src/A.cs","to_file":"src/B.cs"},
         "since":"2026-12-22T07:00:00.000Z","live":true,"note":null,"label":"General-Purpose","anonymous":true,"name":"General-Purpose","file":"src/B.cs","agent_id":"a1"}
        """;

    private static ColonyView Read(string rows) =>
        ColonyReader.Read($$"""{"model_version":1,"features":[],"agents":[],"anonymous_presence":[{{rows}}]}""");

    [Fact]
    public void A_row_is_read_with_its_name_file_worktree_and_walk_files()
    {
        var row = Assert.Single(Read(Row).Anonymous);

        Assert.Equal(("walking", "walking", "farm"), (row.State, row.Animation, row.Place));
        Assert.Equal("General-Purpose", row.Name);
        Assert.Equal("General-Purpose", row.Label);
        Assert.Equal("src/B.cs", row.File);
        Assert.Equal(("C:/r/w1", "b1"), (row.WorktreePath, row.Branch));
        Assert.Equal(new WalkView("farm", "farm", "2026-12-22T07:00:00.000Z", "2026-12-22T07:00:10.000Z") { FromFile = "src/A.cs", ToFile = "src/B.cs" }, row.Walk);
    }

    [Fact]
    public void An_older_colony_JSON_without_the_field_gives_no_anonymous_rows()
    {
        Assert.Empty(ColonyReader.Read("""{"model_version":1,"features":[],"agents":[]}""").Anonymous);
        Assert.Empty(ColonyReader.Read("""{"model_version":1,"anonymous_presence":"junk"}""").Anonymous);
    }

    [Theory]
    [InlineData("""{"state":"sleeping","animation":"sleeping","place":null,"at_house":true}""")]
    [InlineData("""{"state":"working","animation":"welding","place":"farm","at_house":true}""")]
    [InlineData("""{"state":"sleeping","animation":"sleeping","place":"farm","at_house":false}""")]
    [InlineData("""{"animation":"welding","place":"farm"}""")]
    public void A_sleeping_or_housed_or_broken_row_is_dropped(string row)
    {
        Assert.Empty(Read(row).Anonymous);
    }

    [Fact]
    public void A_row_with_a_null_name_has_no_name()
    {
        var row = Assert.Single(Read("""{"state":"working","animation":"welding","place":"colony-center","label":"Anonymous","name":null}""").Anonymous);
        Assert.Null(row.Name);
    }

    [Fact]
    public void Every_reserved_name_of_the_colony_registry_is_left_out_of_the_agents_in_any_case()
    {
        foreach (var name in MarsTown.Colony.Registry.ReservedNames.All)
        {
            var view = ColonyReader.Read($$"""{"model_version":1,"agents":[{"name":"{{name.ToUpperInvariant()}}"},{"name":" {{name}}"}]}""");
            Assert.Empty(view.Agents);
        }
    }
}
