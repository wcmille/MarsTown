using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T013: parsing an agent definition file (research R4).</summary>
public sealed class AgentFileReaderTests
{
    private const string Path = ".claude/agents/x.md";

    private static string File(params string[] lines) => string.Join("\r\n", lines) + "\r\n";

    [Fact]
    public void Name_comes_from_the_front_matter_with_its_first_letter_capitalized()
    {
        var agent = AgentFileReader.Parse(Path, File("---", "name: hodor", "description: builds", "---", "", "name: not this one"));

        Assert.Equal("Hodor", agent.Name);
    }

    [Fact]
    public void A_file_without_front_matter_or_without_a_name_has_no_name()
    {
        Assert.Null(AgentFileReader.Parse(Path, File("name: hodor", "Workplace: farm")).Name);
        Assert.Null(AgentFileReader.Parse(Path, File("---", "description: no name", "---")).Name);
    }

    [Theory]
    [InlineData("Workplace: construction site", new[] { "construction-site" })]
    [InlineData("Workplace: farm, architecture place", new[] { "farm", "architecture-place" })]
    [InlineData("Workplace: farm and architecture place", new[] { "farm", "architecture-place" })]
    [InlineData("Workplace: Farm, Trash_Area and data core", new[] { "farm", "trash-area", "data-core" })]
    [InlineData("workplace: colony center", new[] { "colony-center" })]
    [InlineData("Workplace: landing site, farm, farm", new[] { "landing-site", "farm" })]
    public void Workplace_values_are_split_on_commas_and_the_word_and_then_normalized(string line, string[] types)
    {
        var agent = AgentFileReader.Parse(Path, File("---", "name: wright", line, "---", "", "Workplace: research facility"));

        Assert.Equal(types, agent.WorkplaceTypes);
    }

    [Fact]
    public void A_workplace_line_in_the_body_counts()
    {
        var agent = AgentFileReader.Parse(Path, File("---", "name: wright", "---", "", "Workplace: farm"));

        Assert.Equal(["farm"], agent.WorkplaceTypes);
    }

    [Fact]
    public void No_workplace_line_or_an_empty_one_means_no_workplace()
    {
        Assert.Null(AgentFileReader.Parse(Path, File("---", "name: scrooge", "---")).WorkplaceTypes);
        Assert.Null(AgentFileReader.Parse(Path, File("---", "name: scrooge", "Workplace:  ", "---")).WorkplaceTypes);
    }
}
