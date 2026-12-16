using MarsTown.Workplaces.Tests.Harness;

namespace MarsTown.Workplaces.Tests;

/// <summary>T010: open suggestions and findings from events (research R4, data-model.md Open item).</summary>
public sealed class OpenItemsTests : IDisposable
{
    private readonly WorkplaceStore s = new();

    public void Dispose() => s.Dispose();

    private IReadOnlyList<OpenItem> Open() => OpenItems.Read(s.Store);

    [Fact]
    public void A_suggestion_is_an_open_item_with_its_agent_id_title_and_time()
    {
        var id = s.Report(Reports.Suggestion("S-1", "Cache the agent notes"));

        var item = Assert.Single(Open());

        Assert.Equal(new OpenItem("Xavier", "suggestion", "S-1", "Cache the agent notes", false, s.RecordedAt(id), id), item);
    }

    [Fact]
    public void A_resolved_from_the_same_agent_naming_the_id_closes_it()
    {
        s.Report(Reports.Suggestion("S-1", "one"));
        s.Report(Reports.Suggestion("S-2", "two"));
        s.Report(Reports.Resolved("S-1"));

        Assert.Equal(["S-2"], Open().Select(i => i.Id));
    }

    [Fact]
    public void A_resolved_written_by_the_commander_for_the_agent_closes_it()
    {
        s.Report(Reports.Suggestion("S-1", "one"));
        s.Report(Reports.Resolved("S-1", actor: "commander"));

        Assert.Empty(Open());
    }

    [Fact]
    public void A_resolved_naming_no_open_item_is_ignored()
    {
        s.Report(Reports.Suggestion("S-1", "one"));
        s.Report(Reports.Resolved("S-9"));
        s.Report(Reports.Resolved("S-1", agent: "Scrooge"));

        Assert.Equal(["S-1"], Open().Select(i => i.Id));
    }

    [Fact]
    public void A_repeated_id_from_one_agent_is_one_item_and_the_first_title_stays()
    {
        var first = s.Report(Reports.Suggestion("S-1", "first"));
        s.Report(Reports.Suggestion("S-1", "second"));

        var item = Assert.Single(Open());
        Assert.Equal(("first", first), (item.Title, item.EventId));
    }

    [Fact]
    public void A_resolved_item_does_not_open_again_when_its_id_is_reported_again()
    {
        s.Report(Reports.Suggestion("S-1", "first"));
        s.Report(Reports.Resolved("S-1"));
        s.Report(Reports.Suggestion("S-1", "again"));

        Assert.Empty(Open());
    }

    [Fact]
    public void Needs_decision_defaults_to_false_and_is_read_when_given()
    {
        s.Report(Reports.Finding("F-1", "plain"));
        s.Report(Reports.Finding("F-2", "decide", needsDecision: true));
        s.Report(Reports.Finding("F-3", "said no", needsDecision: false));

        Assert.Equal([("F-1", false), ("F-2", true), ("F-3", false)], Open().Select(i => (i.Id, i.NeedsDecision)));
        Assert.All(Open(), i => Assert.Equal(("Scrooge", "finding"), (i.Agent, i.Kind)));
    }

    [Fact]
    public void Items_are_ordered_by_event_id_across_agents_and_kinds()
    {
        s.Report(Reports.Finding("F-1", "a"));
        s.Report(Reports.Suggestion("S-1", "b"));
        s.Report(Reports.Finding("F-2", "c"));

        Assert.Equal(["F-1", "S-1", "F-2"], Open().Select(i => i.Id));
    }

    [Fact]
    public void T051_a_finding_carries_the_feature_of_its_report_and_null_when_absent()
    {
        s.Report(Reports.Finding("F-1", "a", feature: "004-map-ui-shell"));
        s.Report(Reports.Finding("F-2", "b"));

        Assert.Equal([("F-1", "004-map-ui-shell"), ("F-2", null)], Open().Select(i => (i.Id, i.Feature)));
    }

    [Fact]
    public void T051_a_repeated_id_keeps_the_first_events_feature()
    {
        s.Report(Reports.Finding("F-1", "a", feature: "004"));
        s.Report(Reports.Finding("F-1", "a again", feature: "005"));

        Assert.Equal("004", Assert.Single(Open()).Feature);
    }

    [Fact]
    public void Report_text_with_markup_or_a_path_stays_data()
    {
        const string Title = "<script>alert(1)</script> see C:\\Windows\\system32 and ../../etc";
        s.Report(Reports.Suggestion("S-1", Title));

        Assert.Equal(Title, Assert.Single(Open()).Title);
    }
}
