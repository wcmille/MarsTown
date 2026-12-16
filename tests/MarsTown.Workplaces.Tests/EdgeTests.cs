using System.Text.Json.Nodes;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;
using MarsTown.Workplaces.Tests.Harness;

namespace MarsTown.Workplaces.Tests;

/// <summary>T016: edge cases of the open items, the contributor and the two beacon kinds (spec edge cases).</summary>
public sealed class EdgeTests : IDisposable
{
    private static readonly ColonyModel NoColony = new([], [], [], [], [], [], [], []);
    private readonly WorkplaceStore s = new();

    public void Dispose() => s.Dispose();

    private DeskContext Desk(ColonyStore? store) => new(s.Root, NoColony, store);

    private static JsonNode? Findings(ColonyStore store)
    {
        var extensions = new ColonyExtensions();
        new WorkplaceContributor(store).Contribute(new ColonyContext(NoColony, null), extensions);
        return extensions.PlaceFields("audit-office").SingleOrDefault(f => f.Key == "findings").Value;
    }

    [Fact]
    public void With_no_store_there_are_no_items_no_beacon_items_and_no_error()
    {
        Assert.Empty(OpenItems.Read(s.Store));
        Assert.Null(Findings(s.Store));
        Assert.Empty(new XavierSuggestionBeaconKind().List(Desk(null)));
        Assert.Empty(new ScroogeFindingBeaconKind().List(Desk(null)));
    }

    [Fact]
    public void A_store_that_cannot_be_read_gives_no_items_and_no_error()
    {
        s.Report(Reports.Suggestion("S-1", "one"));
        SqliteFiles.Replace(s.Worktree.DatabasePath, "this is not a SQLite database, it is plain text that is long enough to be read as a header....");

        Assert.Empty(OpenItems.Read(s.Store));
        Assert.Empty(new XavierSuggestionBeaconKind().List(Desk(s.Store)));
    }

    [Fact]
    public void Rows_of_a_newer_template_version_are_not_read()
    {
        s.Report(Reports.Suggestion("S-1", "one"));
        s.InsertNewerVersionRow("suggestion", """{"id":"S-2","title":"from the future"}""");
        s.InsertNewerVersionRow("resolved", """{"ref":"S-1"}""");

        Assert.Equal(["S-1"], OpenItems.Read(s.Store).Select(i => i.Id));
    }

    [Fact]
    public void A_title_of_200_characters_is_kept_whole_in_the_json_and_cut_for_the_desk_list()
    {
        var title = new string('x', 190) + " the end.";
        title += new string('y', 200 - title.Length);
        s.Report(Reports.Suggestion("S-1", title));
        s.Report(Reports.Finding("F-1", title, needsDecision: true));

        Assert.Equal(title, (string?)Findings(s.Store)![0]!["title"]);
        var item = Assert.Single(new XavierSuggestionBeaconKind().List(Desk(s.Store)));
        Assert.Equal((QuestionBeacon.Shorten(title), title), (item.Subject, item.Text));
        Assert.Equal(QuestionBeacon.MaxSubject, item.Subject.Length);
        var decision = new ScroogeFindingBeaconKind();
        Assert.Equal("Scrooge: " + QuestionBeacon.Shorten(title), decision.LabelFor(decision.List(Desk(s.Store))));
    }

    [Fact]
    public void A_resolved_before_its_item_does_not_end_it()
    {
        s.Report(Reports.Resolved("S-1"));
        s.Report(Reports.Suggestion("S-1", "one"));

        Assert.Equal(["S-1"], OpenItems.Read(s.Store).Select(i => i.Id));
    }

    [Fact]
    public void The_same_id_from_two_agents_is_two_items_and_a_resolved_ends_only_its_agents()
    {
        s.Report(Reports.Suggestion("X-1", "Xavier's"));
        s.Report(Reports.Finding("X-1", "Scrooge's"));
        s.Report(Reports.Resolved("X-1", agent: "Scrooge"));

        Assert.Equal([("Xavier", "X-1")], OpenItems.Read(s.Store).Select(i => (i.Agent, i.Id)));
    }

    [Fact]
    public void Agent_names_match_ignoring_case_as_the_colony_matches_them()
    {
        s.Report(Reports.Suggestion("S-1", "one", agent: "xavier"));
        s.Report(Reports.Resolved("S-1", agent: "XAVIER"));
        s.Report(Reports.Suggestion("S-2", "two", agent: "xavier"));

        Assert.Equal(["S-2"], new XavierSuggestionBeaconKind().List(Desk(s.Store)).Select(i => i.Ref));
    }

    [Fact]
    public void Reading_writes_nothing_to_the_store()
    {
        s.Report(Reports.Suggestion("S-1", "one"));
        s.Report(Reports.Finding("F-1", "two", needsDecision: true));
        var before = s.Store.History(new HistoryFilter()).Rows.Count;

        OpenItems.Read(s.Store);
        Findings(s.Store);
        new ScroogeFindingBeaconKind().List(Desk(s.Store));

        Assert.Equal(before, s.Store.History(new HistoryFilter()).Rows.Count);
    }
}

/// <summary>Replaces a SQLite database and its side files with <paramref name="text"/>.</summary>
internal static class SqliteFiles
{
    public static void Replace(string path, string text)
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var side in new[] { path + "-wal", path + "-shm" }.Where(File.Exists))
        {
            File.Delete(side);
        }

        File.WriteAllText(path, text);
    }
}
