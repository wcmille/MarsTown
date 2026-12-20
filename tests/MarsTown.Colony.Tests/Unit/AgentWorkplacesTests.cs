using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T053: workplaces from <c>docs/Agent_Workplaces.md</c> when an agent file has no <c>Workplace:</c> line.</summary>
public sealed class AgentWorkplacesTests : IDisposable
{
    private const string Docs = """
        # Agent workplaces

        ## Format

        - One line per agent: `- <agent file name without .md>: <place>[, <place>...]`
        - A `Workplace:` line inside an agent definition file takes precedence.

        ## Workplaces

        - hodor: construction-site
        - wright: farm, architecture place
        - picard: research-facility
        - ghost: farm
        """;

    private readonly ColonyFixture fixture = new(git: false);

    public AgentWorkplacesTests()
    {
        fixture.WriteFile(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nNo workplace line.\n");
        fixture.WriteFile(".claude/agents/wright.md", "---\nname: wright\n---\n");
        fixture.WriteFile(".claude/agents/picard.md", "---\nname: picard\n---\n\nWorkplace: colony center\n");
        fixture.WriteFile(".claude/agents/scrooge.md", "---\nname: scrooge\n---\n");
    }

    public void Dispose() => fixture.Dispose();

    private Dictionary<string, IReadOnlyList<string>?> Read() =>
        AgentFileReader.ReadAll(fixture.Folder).ToDictionary(a => a.Name!, a => a.WorkplaceTypes);

    [Fact]
    public void An_agent_file_without_a_workplace_line_takes_its_types_from_the_docs_file()
    {
        fixture.WriteFile("docs/Agent_Workplaces.md", Docs);

        var types = Read();

        Assert.Equal(["construction-site"], types["Hodor"]);
        Assert.Equal(["farm", "architecture-place"], types["Wright"]);
    }

    [Fact]
    public void A_workplace_line_in_the_agent_file_wins_over_the_docs_file()
    {
        fixture.WriteFile("docs/Agent_Workplaces.md", Docs);

        Assert.Equal(["colony-center"], Read()["Picard"]);
    }

    [Fact]
    public void An_entry_for_an_agent_without_a_file_is_ignored_and_an_agent_without_an_entry_has_no_workplace()
    {
        fixture.WriteFile("docs/Agent_Workplaces.md", Docs);

        var types = Read();

        Assert.Equal(["Hodor", "Picard", "Scrooge", "Wright"], types.Keys.Order(StringComparer.Ordinal));
        Assert.Null(types["Scrooge"]);
    }

    [Fact]
    public void Without_the_docs_file_agents_without_a_workplace_line_have_no_workplace()
    {
        var types = Read();

        Assert.Null(types["Hodor"]);
        Assert.Equal(["colony-center"], types["Picard"]);
    }

    [Fact]
    public void An_uppercase_agent_name_in_the_docs_file_matches_the_agent_file()
    {
        fixture.WriteFile("docs/Agent_Workplaces.md", "- Hodor: construction-site\n");

        var types = Read();

        Assert.Equal(["construction-site"], types["Hodor"]);
    }
}
