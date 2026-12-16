using System.Text.Json.Nodes;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests;

/// <summary>
/// 009 T034: a window opened on a project folder reads the aliens from the folder's store through feature 009's
/// contributor, beside presence. Nothing of the site is drawn yet (the drawing waits for the mockup, T027).
/// </summary>
public sealed class FolderAlienTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public FolderAlienTests()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell"));
        File.WriteAllText(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell", "spec.md"), "# Feature Specification: Map\n\n**Status**: Planned\n");
    }

    public void Dispose() => repo.Dispose();

    private void Report(JsonObject report)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock).Report(report.ToJsonString()));
    }

    private static JsonObject BugFound(int count) => new()
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = "Floyd",
        ["kind"] = "bug_found",
        ["detail"] = new JsonObject
        {
            ["count"] = count,
            ["bugs"] = new JsonArray([.. Enumerable.Range(0, count).Select(i => (JsonNode)new JsonObject { ["id"] = $"B{i}", ["description"] = "a bug" })]),
        },
    };

    [Fact]
    public void Floyds_report_of_3_bugs_puts_the_aliens_section_in_the_folders_colony_and_the_site_in_the_view()
    {
        Report(BugFound(3));

        var colony = JsonNode.Parse(new FolderSource(repo.MainPath, clock).Colony().Colony)!;
        var session = MapSession.ForFolder(repo.MainPath, clock);
        session.Update(TimeSpan.Zero, focused: false);

        Assert.Equal(3, colony["aliens"]!["count"]!.GetValue<int>());
        Assert.Single(colony["aliens"]!["sites"]!.AsArray());
        Assert.Equal(3, colony["objects"]!.AsArray().Count(o => (string)o!["kind"]! == "alien"));
        Assert.Equal(3, session.View.Alien!.Sites[0].Shapes.Count);
        Assert.Equal("at_site", session.View.Alien.Sites[0].Floyd);
    }

    [Fact]
    public void A_second_Floyd_in_a_second_worktree_adds_a_second_site()
    {
        Report(BugFound(3));
        var second = repo.AddWorktree("second", "fix-second");
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(new ColonyStore(RepositoryLocator.Locate(second), clock).Report(BugFound(2).ToJsonString()));

        var session = MapSession.ForFolder(repo.MainPath, clock);
        session.Update(TimeSpan.Zero, focused: false);

        var sites = session.View.Alien!.Sites;
        Assert.Equal([0, 1], sites.Select(s => s.Index));
        Assert.Equal(3, sites.Single(s => s.Worktree == RepositoryLocator.Locate(repo.MainPath).WorktreePath).Count);
        Assert.Equal(2, sites.Single(s => s.Worktree == RepositoryLocator.Locate(second).WorktreePath).Count);
    }

    [Fact]
    public void With_no_alien_the_folders_colony_has_no_aliens_section_and_the_view_no_site()
    {
        Report(new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "started", ["feature"] = "004" });

        var colony = JsonNode.Parse(new FolderSource(repo.MainPath, clock).Colony().Colony)!.AsObject();
        var session = MapSession.ForFolder(repo.MainPath, clock);
        session.Update(TimeSpan.Zero, focused: false);

        Assert.False(colony.ContainsKey("aliens"));
        Assert.Null(session.View.Alien);
    }
}
