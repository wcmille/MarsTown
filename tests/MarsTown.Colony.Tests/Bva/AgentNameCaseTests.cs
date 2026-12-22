using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Bva;

public sealed class AgentNameCaseTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);
    private readonly TestClock clock = new();

    public AgentNameCaseTests()
    {
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        fixture.WriteFile(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nWorkplace: construction site\n");
        fixture.Commit("fixture");
    }

    public void Dispose() => fixture.Dispose();

    // Boundary: agent-name case. The colony matches agent names ignoring case, but the store keeps one latest event
    // per exact name; when the newer report uses the other case ("Hodor" then "hodor"), the older row sorts first
    // and wins, so the agent stays at its building with a stale live "started" after it reported done.
    [Fact]
    public void The_latest_report_wins_when_the_agent_reports_under_another_case()
    {
        const string first = "Hodor";
        const string second = "hodor";
        var store = new ColonyStore(RepositoryLocator.Locate(fixture.Folder), clock);
        var writer = new StoreWriter(store);
        Assert.Null(writer.Report(new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = first, ["kind"] = "started", ["feature"] = "001-a" }));
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Null(writer.Report(new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = second, ["kind"] = "done", ["feature"] = "001-a" }));

        var agent = Assert.Single(ColonyOpener.Open(fixture.Folder, new StoreReader(store)).Agents);

        Assert.Equal("done", agent.LastReport!.Kind);
        Assert.Equal("house:hodor", agent.Place);
    }
}
