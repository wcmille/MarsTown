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

    private sealed class FakeMain(params string[] landed) : Aliens.IMainHistory
    {
        public IReadOnlySet<string>? OnMain(IReadOnlyCollection<string> commits) => commits.Intersect(landed).ToHashSet();
    }

    private static JsonObject Result(string test, string color, string? commit = null)
    {
        var result = new JsonObject { ["test"] = test, ["result"] = color };
        if (commit is not null)
        {
            result["commit"] = commit;
        }

        return new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "agent",
            ["agent"] = "Floyd",
            ["kind"] = "test_result",
            ["detail"] = new JsonObject { ["source"] = "agent", ["outcome"] = "ok", ["results"] = new JsonArray(result) },
        };
    }

    private static Scene.Scene SceneOf(FolderSource source) => Scene.SceneBuilder.Build(Scene.ColonyReader.Read(source.Colony().Colony), []);

    private static int Count(Scene.Scene scene, string part) => scene.Primitives.Count(p => p.Kind == "alien" && p.Part == part);

    [Fact]
    public void Us6_the_dead_body_whose_fix_is_on_main_is_not_drawn_and_the_label_is_the_open_count()
    {
        // 009 T068, SC-007: two dead aliens, fixes aaa1111 (on main) and bbb2222 (not), and one open alien.
        var bugs = BugFound(3);
        bugs["detail"]!["bugs"]![0]!["test"] = "N.C.A";
        bugs["detail"]!["bugs"]![1]!["test"] = "N.C.B";
        Report(bugs);
        Report(Result("N.C.A", "red"));
        Report(Result("N.C.B", "red"));
        Report(Result("N.C.A", "green", "aaa1111"));
        Report(Result("N.C.B", "green", "bbb2222"));

        var hidden = SceneOf(new FolderSource(repo.MainPath, clock, new FakeMain("aaa1111")));
        var all = SceneOf(new FolderSource(repo.MainPath, clock, null));

        Assert.Equal((1, 1), (Count(hidden, "alien_dead"), Count(hidden, "alien_open")));
        Assert.Equal("1", hidden.Primitives.OfType<Scene.TextPrimitive>().Single(t => t.Part == "alien_count").Text);
        Assert.Equal(2, Count(all, "alien_dead"));
    }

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
