using System.Text.Json.Nodes;
using MarsTown.Scene;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests;

/// <summary>
/// Task T040: the window's session reads a real project folder through 003's model and the ticker through 003's store
/// reader, and changes nothing (FR-001, FR-015).
/// </summary>
public sealed class EndToEndTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Us1_sc4_the_MarsTown_repo_shows_its_own_specs_as_buildings()
    {
        var root = RepoRoot();
        var session = MapSession.ForFolder(root);

        session.Update(TimeSpan.Zero, focused: false);

        var buildings = session.Scene.Primitives.Where(p => p.Kind == "building").Select(p => p.ObjectId).Distinct().ToList();
        foreach (var spec in Directory.GetDirectories(Path.Combine(root, "specs")).Select(Path.GetFileName))
        {
            Assert.Contains("building:" + spec, buildings);
        }
    }

    [Fact]
    public void Us4_sc1_a_specs_folder_without_specs_or_database_shows_only_the_data_core_and_creates_no_database()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs"));
        var session = MapSession.ForFolder(repo.MainPath);

        session.Update(TimeSpan.Zero, focused: false);

        Assert.DoesNotContain(session.Scene.Primitives, p => p.Kind is "building" or "house");
        Assert.Contains(session.Scene.Primitives, p => p.Kind == "data-core");
        Assert.Equal(SceneBuilder.EmptyColonyBanner, session.Scene.Banner);
        Assert.Contains(session.Scene.Primitives.OfType<TextPrimitive>(), t => t.Part == "ticker_text" && t.Text == SceneBuilder.EmptyColonyBanner);
        Assert.False(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void The_ticker_shows_the_stores_history_events()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell"));
        File.WriteAllText(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell", "spec.md"), "# Map\n\n**Status**: Planned\n");
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), new TestClock());
        var report = new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "started", ["feature"] = "004-map-ui-shell", ["message"] = "Starting" };
        var stored = store.Report(report.ToJsonString());
        Assert.True(stored is ReportStored, stored.ToJson().ToJsonString());
        var events = File.GetLastWriteTimeUtc(repo.DatabasePath);

        var session = MapSession.ForFolder(repo.MainPath);
        session.Update(TimeSpan.Zero, focused: false);

        Assert.Contains(session.Scene.Primitives.OfType<TextPrimitive>(), t => t.Part == "ticker_text" && t.Text == "Hodor started work on feature 004-map-ui-shell");
        Assert.Equal(events, File.GetLastWriteTimeUtc(repo.DatabasePath));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("MarsTown.sln not found above the test output");
    }
}
