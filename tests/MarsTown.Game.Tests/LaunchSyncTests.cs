using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests;

/// <summary>
/// 004 T087 (FR-015's one exception, 003 FR-014 amended 2026-12-16): opening a folder runs 003's status sync once
/// before the first draw, so a building is not stale only because nobody ran <c>marstown sync-status</c>. The render
/// command, the folder source and the session's refresh still write nothing.
/// </summary>
public sealed class LaunchSyncTests : IDisposable
{
    private const string Feature = "001-a";
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public LaunchSyncTests()
    {
        var spec = Path.Combine(repo.MainPath, "specs", Feature);
        Directory.CreateDirectory(spec);
        File.WriteAllText(Path.Combine(spec, "spec.md"), "# Feature Specification: A\n\n**Status**: Planned (2026-12-16)\n");
    }

    public void Dispose() => repo.Dispose();

    private ColonyStore Store() => new(RepositoryLocator.Locate(repo.MainPath), clock);

    /// <summary>An available store with one report and no status copy, so the spec is out of step.</summary>
    private void CreateStore()
    {
        var report = new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "done", ["message"] = "done" };
        Assert.IsType<ReportStored>(Store().Report(report.ToJsonString()));
    }

    private int Events() => Store().History(new HistoryFilter()).Rows.Count;

    private IReadOnlyList<SpecStatusCopy> Copies() => new StoreReader(Store()).SpecStatuses();

    [Fact]
    public void Launch_syncs_the_status_before_the_first_draw_so_the_building_is_not_stale()
    {
        CreateStore();

        var (session, _) = ProjectParts.Launch(repo.MainPath, clock);
        session.Update(TimeSpan.Zero, focused: false);

        var feature = Assert.Single(session.View.Features);
        Assert.Equal(true, feature.StatusSynced);
        Assert.False(Scene.Staleness.IsFeatureStale(session.View, feature));
        Assert.Equal("Planned", Assert.Single(Copies()).Status);
    }

    // Performance: each locate starts git. The status sync, the beacons and the map's folder source share one.
    [Fact]
    public void Launch_locates_the_repository_once_for_the_status_sync_and_the_beacons()
    {
        CreateStore();
        var calls = 0;

        var (_, beacons) = ProjectParts.Launch(repo.MainPath, clock, folder =>
        {
            calls++;
            return RepositoryLocator.TryLocate(folder);
        });

        Assert.Equal(1, calls);
        Assert.Equal("Planned", Assert.Single(Copies()).Status);
        Assert.NotNull(beacons);
    }

    // Performance (G13): when the one locate finds no repository, the map reads no store, so it did not locate again.
    [Fact]
    public void Launch_gives_the_map_the_located_repository_so_its_folder_source_locates_none_of_its_own()
    {
        CreateStore();

        var (session, _) = ProjectParts.Launch(repo.MainPath, clock, _ => null);
        session.Update(TimeSpan.Zero, focused: false);

        Assert.Empty(session.LastHistory);
    }

    [Fact]
    public void Launch_of_a_folder_without_specs_locates_nothing()
    {
        var calls = 0;

        ProjectParts.Launch(repo.OutsidePath, clock, _ =>
        {
            calls++;
            return null;
        });

        Assert.Equal(0, calls);
    }

    [Fact]
    public void Launch_outside_a_repository_throws_nothing_and_draws_the_map()
    {
        var folder = Path.Combine(repo.OutsidePath, "project");
        Directory.CreateDirectory(Path.Combine(folder, "specs", Feature));
        File.WriteAllText(Path.Combine(folder, "specs", Feature, "spec.md"), "**Status**: Draft\n");

        var (session, _) = ProjectParts.Launch(folder, clock);

        Assert.True(session.Update(TimeSpan.Zero, focused: false));
        Assert.Contains(session.Scene.Primitives, p => p.Kind == "building");
    }

    [Fact]
    public void Launch_with_an_unreadable_store_throws_nothing_and_leaves_it_alone()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(repo.DatabasePath)!);
        File.WriteAllText(repo.DatabasePath, "not a database");

        var (session, _) = ProjectParts.Launch(repo.MainPath, clock);

        Assert.True(session.Update(TimeSpan.Zero, focused: false));
        Assert.Contains(session.Scene.Primitives, p => p.Kind == "building");
        Assert.Equal("not a database", File.ReadAllText(repo.DatabasePath));
    }

    [Fact]
    public void Launch_with_no_store_creates_none()
    {
        var (session, _) = ProjectParts.Launch(repo.MainPath, clock);
        session.Update(TimeSpan.Zero, focused: false);

        Assert.False(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void Render_of_a_colony_file_inside_a_project_writes_nothing_to_its_store()
    {
        CreateStore();
        var colony = Path.Combine(repo.MainPath, "colony.json");
        File.WriteAllText(colony, new FolderSource(repo.MainPath, clock).Colony().Colony);
        var events = Events();

        var code = Program.Run(["--render", colony, Path.Combine(repo.MainPath, "out.png")], TextWriter.Null);

        Assert.Equal(0, code);
        Assert.Equal(events, Events());
        Assert.Empty(Copies());
    }

    [Fact]
    public void The_folder_source_and_the_sessions_refresh_write_nothing()
    {
        CreateStore();
        var events = Events();

        var colony = new FolderSource(repo.MainPath, clock).Colony().Colony;
        var session = MapSession.ForFolder(repo.MainPath, clock);
        session.Update(TimeSpan.Zero, focused: false);
        session.Update(MapSession.RefreshEvery, focused: true);

        Assert.Equal(events, Events());
        Assert.Empty(Copies());
        Assert.Equal(false, Assert.Single(session.View.Features).StatusSynced);
        Assert.Contains("\"status_synced\":false", colony, StringComparison.Ordinal);
    }
}
