using System.Text.Json.Nodes;
using MarsTown.Scene;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// Feature 014 in the game: both beacon kinds reach the map's colony from the folder's store, with their places (006
/// US6, 014 A1), and the findings are listed at the audit office. Their shapes and lists are 006's
/// (BeaconLayerTests, BeaconPanelTests).
/// </summary>
public sealed class WorkplaceDeskTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public WorkplaceDeskTests()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell"));
        File.WriteAllText(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell", "spec.md"), "# Feature Specification: Map\n\n**Status**: Planned\n");
    }

    public void Dispose() => repo.Dispose();

    private void Report(string agent, string kind, JsonObject detail, string? feature = null)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        var report = new JsonObject { ["template_version"] = 2, ["actor"] = "agent", ["agent"] = agent, ["kind"] = kind, ["detail"] = detail };
        if (feature is not null)
        {
            report["feature"] = feature;
        }

        Assert.IsType<ReportStored>(new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock).Report(report.ToJsonString()));
    }

    [Fact]
    public void The_game_map_shows_both_kinds_from_the_folders_store_over_their_offices()
    {
        Report("Xavier", "suggestion", new JsonObject { ["id"] = "S-1", ["title"] = "one" });
        Report("Scrooge", "finding", new JsonObject { ["id"] = "F-1", ["title"] = "decide", ["needs_decision"] = true });

        var view = ColonyReader.Read(new FolderSource(repo.MainPath, clock, null).Colony().Colony);

        Assert.Equal(
            [("xavier-suggestion", "review-office"), ("scrooge-finding", "audit-office")],
            view.Beacons.Select(b => (b.Kind, b.Place)));
        Assert.Equal(1, view.Beacons.Single(b => b.Kind == "scrooge-finding").NeedsDecision);
    }

    [Fact]
    public void The_games_colony_lists_the_findings_at_the_audit_office_whatever_feature_they_name()
    {
        Report("Scrooge", "finding", new JsonObject { ["id"] = "F-1", ["title"] = "Tasks ticked in a Draft spec" }, feature: "004");
        Report("Scrooge", "started", new JsonObject());
        Directory.CreateDirectory(Path.Combine(repo.MainPath, ".claude", "agents"));
        File.WriteAllText(Path.Combine(repo.MainPath, ".claude", "agents", "scrooge.md"), "---\nname: scrooge\n---\n");
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "docs"));
        File.WriteAllText(Path.Combine(repo.MainPath, "docs", "Agent_Workplaces.md"), "# Agent workplaces\n\n- scrooge: audit-office\n");

        var colony = JsonNode.Parse(new FolderSource(repo.MainPath, clock, null).Colony().Colony)!;

        var office = colony["places"]!.AsArray().Single(p => (string)p!["id"]! == "audit-office")!;
        var building = colony["places"]!.AsArray().Single(p => (string)p!["id"]! == "construction-site:004-map-ui-shell")!;
        Assert.Equal(("F-1", "004", false), ((string?)office["findings"]?[0]?["id"], (string?)office["findings"]?[0]?["feature"], building.AsObject().ContainsKey("findings")));
    }
}
