using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// Feature 014 T033, T034 (workplaces.png panel 4): the Scrooge finding beacon (a triangle) and the Xavier suggestion
/// beacon (a pentagon) on the desk with their short labels and lists, and both kinds and the findings registered in the game.
/// </summary>
public sealed class WorkplaceDeskTests : IDisposable
{
    private const string Beacons = """
        {"nothing_waiting":false,"notes":[],"beacons":[
          {"kind":"scrooge-finding","label":"Scrooge: 004 tasks say Planned","count":1,"items":[
            {"ref":"F-12","subject":"004 tasks say Planned","raised_by":"Scrooge","raised_at":"2026-12-16T09:00:00.000Z","deferred":false,"text":"004 tasks say Planned, the status line says Draft","note":null}]},
          {"kind":"xavier-suggestion","label":"Xavier: 2","count":2,"items":[
            {"ref":"S-1","subject":"Give Floyd a shorter report line","raised_by":"Xavier","raised_at":"2026-12-16T09:10:00.000Z","deferred":false,"text":"Give Floyd a shorter report line","note":null},
            {"ref":"S-2","subject":"Merge two near-equal notes files","raised_by":"Xavier","raised_at":"2026-12-16T09:20:00.000Z","deferred":false,"text":"Merge two near-equal notes files","note":null}]}]}
        """;

    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public WorkplaceDeskTests()
    {
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell"));
        File.WriteAllText(Path.Combine(repo.MainPath, "specs", "004-map-ui-shell", "spec.md"), "# Feature Specification: Map\n\n**Status**: Planned\n");
    }

    public void Dispose() => repo.Dispose();

    private static List<string> Texts(Scene.Scene scene) => [.. scene.Primitives.OfType<TextPrimitive>().Select(t => t.Text)];

    [Fact]
    public void The_Scrooge_beacon_is_a_triangle_and_the_Xavier_beacon_a_pentagon_with_their_short_labels()
    {
        var scene = DeskPanelTests.Build(Beacons);

        var shapes = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "beacon").ToList();
        Assert.Equal([("beacon:scrooge-finding", 3), ("beacon:xavier-suggestion", 5)], shapes.Select(s => (s.ObjectId, s.Points.Count)));
        var labels = scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "beacon_label").Select(t => t.Text);
        Assert.Equal(["Scrooge findings", "Xavier suggestions"], labels);
    }

    [Fact]
    public void The_lists_have_their_titles_and_items_and_a_selected_item_shows_its_full_text()
    {
        var scrooge = Texts(DeskPanelTests.Build(Beacons, new DeskPanelState(OpenKind: "scrooge-finding", SelectedRef: "F-12")));
        var xavier = Texts(DeskPanelTests.Build(Beacons, new DeskPanelState(OpenKind: "xavier-suggestion")));

        Assert.Contains("Scrooge findings awaiting a decision (1)", scrooge);
        Assert.Contains(scrooge, t => t.Contains("the status line says Draft", StringComparison.Ordinal));
        Assert.Contains("Xavier suggestions (2)", xavier);
        Assert.Contains("Give Floyd a shorter report line", xavier);
        Assert.Contains("raised by Xavier - 2026-12-16 09:10", xavier);
    }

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
    public void The_game_desk_shows_both_kinds_from_the_folders_store()
    {
        Report("Xavier", "suggestion", new JsonObject { ["id"] = "S-1", ["title"] = "one" });
        Report("Scrooge", "finding", new JsonObject { ["id"] = "F-1", ["title"] = "decide", ["needs_decision"] = true });

        var desk = DeskController.ForFolder(repo.MainPath, clock)!;
        desk.Toggle();

        var beacons = desk.Scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "beacon").Select(p => p.ObjectId);
        Assert.Contains("beacon:xavier-suggestion", beacons);
        Assert.Contains("beacon:scrooge-finding", beacons);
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
