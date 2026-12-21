using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>
/// A feature named by a report or an action finds its spec by full folder name first, then by number: with
/// <c>002-a</c> and <c>2-b</c>, <c>2-b</c> is <c>2-b</c> although <c>002-a</c> also has number 2 and sorts first.
/// </summary>
public sealed class SpecLookupTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);
    private readonly TestClock clock = new(new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero));

    public SpecLookupTests()
    {
        fixture.WriteFile("specs/002-a/spec.md", "# Feature Specification: A\n**Status**: Planned\n");
        fixture.WriteFile("specs/2-b/spec.md", "# Feature Specification: B\n**Status**: Planned\n");
        fixture.WriteFile(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nWorkplace: construction-site\n");
        fixture.WriteFile(".claude/agents/scrooge.md", "---\nname: scrooge\n---\n\nWorkplace: audit-office\n");
    }

    public void Dispose() => fixture.Dispose();

    [Theory]
    [InlineData("2-b", "2-b")]
    [InlineData("002-a", "002-a")]
    [InlineData("2", "002-a")]
    [InlineData("02", "002-a")]
    public void The_spec_folder_is_found_by_full_name_before_number(string feature, string expected) =>
        Assert.Equal(expected, SpecReader.FindFolder(fixture.Folder, feature));

    [Theory]
    [InlineData("Hodor", "2-b", "construction-site:2-b")]
    [InlineData("Hodor", "2", "construction-site:002-a")]
    [InlineData("Scrooge", "2-b", "construction-site:2-b")]
    public void An_agent_goes_to_the_building_its_live_report_names_by_full_name_before_number(string agent, string feature, string place)
    {
        var store = new FakeStore(clock);
        store.Report(new JsonObject { ["actor"] = "agent", ["agent"] = agent, ["kind"] = "progress", ["feature"] = feature }, clock.UtcNow);

        var colony = ColonyOpener.Open(fixture.Folder, store);

        Assert.Equal(place, Assert.Single(colony.Agents, a => a.Name == agent).Place);
    }
}
