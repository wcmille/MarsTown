namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 018 T008 (FR-010): the scene reads <c>aliens.sites[].shapes[].priority</c>; a missing or unrecognised word reads
/// <c>unknown</c>, so an older colony JSON reads as all unknown, and the rest of the shape is read as before.
/// </summary>
public class AlienPriorityReaderTests
{
    private static AlienShapeView? ReadShape(string priorityMember)
    {
        var json = $$$"""
            {"model_version":1,"features":[],"agents":[],"aliens":{"count":1,"open_wounded":1,"stale":false,"hidden_sites":0,"hidden_open_wounded":0,
             "sites":[{"index":0,"worktree":"C:/work/a","branch":"fix-a","floyd":"at_site","count":1,"open_wounded":1,"stale":false,
               "shapes":[{"id":"41-0","state":"wounded","posture":"tilted","stale":true,"source":"floyd_report","worktree":"C:/work/a","branch":"fix-a","slot":3{{{priorityMember}}}}]}],
             "tracked_tests":[]}}
            """;
        return ColonyReader.Read(json).Alien?.Sites.Single().Shapes.Single();
    }

    [Theory]
    [InlineData("high")]
    [InlineData("medium")]
    [InlineData("low")]
    [InlineData("unknown")]
    public void A_priority_word_is_read_into_the_shape(string word)
    {
        var shape = ReadShape($$""","priority":"{{word}}" """);

        Assert.Equal(new AlienShapeView("41-0", "wounded", "tilted", true, "floyd_report", "C:/work/a", "fix-a", 3, word), shape);
    }

    [Theory]
    [InlineData("")]
    [InlineData(""","priority":"urgent" """)]
    [InlineData(""","priority":"High" """)]
    [InlineData(""","priority":1""")]
    [InlineData(""","priority":null""")]
    [InlineData(""","priority":true""")]
    public void A_missing_or_unrecognised_priority_reads_unknown_and_keeps_the_shape(string member)
    {
        var shape = ReadShape(member);

        Assert.Equal(new AlienShapeView("41-0", "wounded", "tilted", true, "floyd_report", "C:/work/a", "fix-a", 3, "unknown"), shape);
    }
}
