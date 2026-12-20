using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Floyd;

public sealed class StoreReaderEventIdTests
{
    [Fact]
    public void Same_timestamp_narration_after_started_is_not_live()
    {
        using var repo = new FixtureRepo();
        var clock = new TestClock();
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
        var writer = new StoreWriter(store);

        Assert.Null(writer.Report(new() { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "started", ["feature"] = "002-colony-store" }));
        Assert.Null(writer.Report(new() { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "narration", ["feature"] = "002-colony-store", ["message"] = "thinking" }));

        var latest = Assert.Single(new StoreReader(store).LatestPerAgent());

        Assert.Equal("narration", latest.Kind);
        Assert.False(latest.Live);
    }

    [Fact]
    public void Same_timestamp_progress_superseded_by_question_is_not_live_progress()
    {
        using var repo = new FixtureRepo();
        var clock = new TestClock();
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
        var writer = new StoreWriter(store);

        Assert.Null(writer.Report(new() { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "progress", ["feature"] = "002-colony-store" }));
        Assert.Null(writer.Report(new() { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "question", ["feature"] = "002-colony-store" }));

        Assert.Empty(new StoreReader(store).LiveProgress());
    }
}
