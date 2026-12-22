using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>
/// T056, FR-014 as amended 2026-12-16: the game's status sync, run at launch and at Start new day. It writes the
/// status copies when the store is available and otherwise does nothing, never throwing and never creating a store.
/// </summary>
public sealed class GameStatusSyncTests : IDisposable
{
    private const string Feature = "001-a";
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public GameStatusSyncTests()
    {
        var spec = Path.Combine(repo.MainPath, "specs", Feature);
        Directory.CreateDirectory(spec);
        File.WriteAllText(Path.Combine(spec, "spec.md"), "# Feature Specification: A\n\n**Status**: Planned (2026-12-16)\n");
    }

    public void Dispose() => repo.Dispose();

    private ColonyStore Store() => new(RepositoryLocator.Locate(repo.MainPath), clock);

    /// <summary>Makes the store available with one report that is not a status copy.</summary>
    private void CreateStore()
    {
        var report = new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "done", ["message"] = "done" };
        Assert.IsType<ReportStored>(Store().Report(report.ToJsonString()));
    }

    private bool? Synced() => ColonyOpener.Open(repo.MainPath, new StoreReader(Store())).Features.Single().StatusSynced;

    [Fact]
    public void With_an_available_store_the_sync_writes_the_copy_and_the_feature_is_in_step()
    {
        CreateStore();
        Assert.False(Synced());

        var result = GameStatusSync.Run(repo.MainPath, clock);

        Assert.Equal(new SyncResult([new SyncedSpec(Feature, "Planned", false)], 0), result);
        Assert.True(Synced());
    }

    [Fact]
    public void A_second_run_writes_nothing()
    {
        CreateStore();
        GameStatusSync.Run(repo.MainPath, clock);

        Assert.Equal(new SyncResult([], 1), GameStatusSync.Run(repo.MainPath, clock));
    }

    [Fact]
    public void A_missing_store_is_not_created()
    {
        Assert.Null(GameStatusSync.Run(repo.MainPath, clock));
        Assert.False(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void An_unreadable_store_is_left_alone()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(repo.DatabasePath)!);
        File.WriteAllText(repo.DatabasePath, "not a database");

        Assert.Null(GameStatusSync.Run(repo.MainPath, clock));
        Assert.Equal("not a database", File.ReadAllText(repo.DatabasePath));
    }

    [Fact]
    public void A_folder_outside_any_repository_does_nothing()
    {
        Directory.CreateDirectory(Path.Combine(repo.OutsidePath, "specs", Feature));
        File.WriteAllText(Path.Combine(repo.OutsidePath, "specs", Feature, "spec.md"), "**Status**: Draft\n");

        Assert.Null(GameStatusSync.Run(repo.OutsidePath, clock));
    }

    [Fact]
    public void A_folder_without_specs_does_nothing()
    {
        CreateStore();
        Directory.Delete(Path.Combine(repo.MainPath, "specs"), recursive: true);

        Assert.Null(GameStatusSync.Run(repo.MainPath, clock));
    }

    [Fact]
    public void A_located_folder_without_specs_does_nothing()
    {
        CreateStore();
        var repository = RepositoryLocator.Locate(repo.MainPath);
        Directory.Delete(Path.Combine(repo.MainPath, "specs"), recursive: true);

        Assert.Null(GameStatusSync.Run(repo.MainPath, repository, clock));
    }

    [Fact]
    public void A_store_that_refuses_the_copy_does_not_throw()
    {
        var reader = new FakeStore(clock) { State = StoreState.Available };

        Assert.Null(GameStatusSync.Run(repo.MainPath, reader, new RefusingWriter(), clock));
    }

    [Fact]
    public void A_store_that_fails_while_writing_does_not_throw()
    {
        var reader = new FakeStore(clock) { State = StoreState.Available };

        Assert.Null(GameStatusSync.Run(repo.MainPath, reader, new FailingWriter(), clock));
    }

    private sealed class RefusingWriter : IStoreWriter
    {
        public string? Report(JsonObject report) => "refused";
    }

    private sealed class FailingWriter : IStoreWriter
    {
        public string? Report(JsonObject report) => throw new StoreException("database is locked");
    }
}
