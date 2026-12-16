using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T022: the US2 results come out the same when the reports go through feature 002's real store.</summary>
public sealed class Us2StoreTests
{
    [Theory]
    [InlineData("us2-places", new[] { "agents", "places", "objects", "warnings" })]
    [InlineData("us2-expiry-and-missing-feature", new[] { "agents", "warnings" })]
    public void Places_from_real_reports_equal_the_places_from_the_fake(string name, string[] parts)
    {
        var scenario = ScenarioRunner.Load(name);
        scenario["fixture"]!["store"] = "real";

        var result = ScenarioRunner.Check($"{name} (real store)", scenario, ScenarioRunner.DeriveParts(parts));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void A_repository_without_a_store_file_reads_as_missing_and_writes_create_it()
    {
        using var repo = new FixtureRepo();
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), new TestClock());

        Assert.Equal(StoreState.Missing, new StoreReader(store).State);
        Assert.Null(new StoreWriter(store).Report(new() { ["template_version"] = 1, ["actor"] = "watney", ["agent"] = "Watney", ["kind"] = "narration", ["message"] = "hello" }));
        Assert.Equal(StoreState.Available, new StoreReader(store).State);
        Assert.Equal(["hello"], new StoreReader(store).WatneyMessages().Select(m => m.Message));
    }

    [Fact]
    public void A_rejected_report_returns_the_stores_reasons()
    {
        using var repo = new FixtureRepo();
        var writer = new StoreWriter(new ColonyStore(RepositoryLocator.Locate(repo.MainPath), new TestClock()));

        var reasons = writer.Report(new() { ["template_version"] = 1, ["actor"] = "nobody", ["agent"] = "X", ["kind"] = "progress" });

        Assert.NotNull(reasons);
        Assert.Contains("actor", reasons);
    }
}
