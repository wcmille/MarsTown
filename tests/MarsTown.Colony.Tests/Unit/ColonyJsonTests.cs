using MarsTown.Colony.Model;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T009, FR-018: the colony JSON is compact, ordered and stable (contracts/colony-json.md, research R12).</summary>
public sealed class ColonyJsonTests
{
    private static readonly ColonyModel Unordered = new(
        Features:
        [
            new Feature("zeta", null, "zeta", "Draft", null, null, "blueprint", 0, 0, true, 0),
            new Feature("002-b", 2, "B", "Planned", "Planned (2026-12-16)", true, "solid", 1, 11, false, 1.0 / 12),
            new Feature("alpha", null, "alpha", "Draft", "Draft", false, "hologram", 0, 0, true, 0),
            new Feature("001-a", 1, "A", "Draft", "Draft", null, "annotated-hologram", 2, 1, false, 2.0 / 3),
        ],
        Agents:
        [
            new AgentInfo("Picard", true, "house:picard", ["colony-center"], "house:picard", null),
            new AgentInfo("Hodor", true, "house:hodor", ["construction-site"], "construction-site:002-b",
                new LastReport("progress", "002-b", null, "2026-12-16T10:00:00.000Z", true)),
        ],
        Places:
        [
            new Place("house:picard", "house"),
            new Place("data-core", "data-core"),
            new Place("construction-site:002-b", "construction-site"),
            new Place("colony-center", "colony-center"),
        ],
        Objects:
        [
            new MapObject("data-core", "data-core", "data-core", "Data Core"),
            new MapObject("building:002-b", "building", "construction-site:002-b", "002"),
            new MapObject("agent:hodor", "agent", "construction-site:002-b", "Hodor"),
        ],
        Trash:
        [
            new TrashItem("worktree", "old-work", "path-missing"),
            new TrashItem("branch", "done-b", "merged"),
        ],
        Messages:
        [
            new WatneyMessage("Watney", "second", "2026-12-16T10:06:00.000Z"),
            new WatneyMessage("Watney", "first \"quoted\"", "2026-12-16T10:05:00.000Z"),
        ],
        ReviewFlags: [new ReviewFlag("002-b", "Draft", "Planned", "someone")],
        Warnings:
        [
            new Warning("status-missing", "zeta", "no status line; shown as Draft"),
            new Warning("spec-number-missing", "zeta", "no number"),
            new Warning("spec-number-missing", "alpha", "no number"),
        ]);

    [Fact]
    public void Compact_output_has_fixed_property_order_ordered_lists_nulls_rounded_progress_and_one_final_LF()
    {
        var expected = (
            "{'model_version':1,'features':["
            + "{'id':'001-a','number':1,'name':'A','status':'Draft','status_text':'Draft','status_synced':null,'stage':'annotated-hologram','tasks_done':2,'tasks_remaining':1,'placeholder_height':false,'progress':0.6667,'tasks_tentative_done':null},"
            + "{'id':'002-b','number':2,'name':'B','status':'Planned','status_text':'Planned (2026-12-16)','status_synced':true,'stage':'solid','tasks_done':1,'tasks_remaining':11,'placeholder_height':false,'progress':0.0833,'tasks_tentative_done':null},"
            + "{'id':'alpha','number':null,'name':'alpha','status':'Draft','status_text':'Draft','status_synced':false,'stage':'hologram','tasks_done':0,'tasks_remaining':0,'placeholder_height':true,'progress':0,'tasks_tentative_done':null},"
            + "{'id':'zeta','number':null,'name':'zeta','status':'Draft','status_text':null,'status_synced':null,'stage':'blueprint','tasks_done':0,'tasks_remaining':0,'placeholder_height':true,'progress':0,'tasks_tentative_done':null}],"
            + "'agents':["
            + "{'name':'Hodor','known':true,'house':'house:hodor','workplace_types':['construction-site'],'place':'construction-site:002-b','last_report':{'kind':'progress','feature':'002-b','place_type':null,'recorded_at':'2026-12-16T10:00:00.000Z','live':true}},"
            + "{'name':'Picard','known':true,'house':'house:picard','workplace_types':['colony-center'],'place':'house:picard','last_report':null}],"
            + "'places':[{'id':'colony-center','type':'colony-center'},{'id':'construction-site:002-b','type':'construction-site'},{'id':'data-core','type':'data-core'},{'id':'house:picard','type':'house'}],"
            + "'objects':[{'id':'agent:hodor','kind':'agent','place':'construction-site:002-b','label':'Hodor'},{'id':'building:002-b','kind':'building','place':'construction-site:002-b','label':'002'},{'id':'data-core','kind':'data-core','place':'data-core','label':'Data Core'}],"
            + "'trash':[{'kind':'branch','name':'done-b','reason':'merged'},{'kind':'worktree','name':'old-work','reason':'path-missing'}],"
            + "'messages':[{'from':'Watney','text':'first \\'quoted\\'','recorded_at':'2026-12-16T10:05:00.000Z'},{'from':'Watney','text':'second','recorded_at':'2026-12-16T10:06:00.000Z'}],"
            + "'review_flags':[{'feature':'002-b','from':'Draft','to':'Planned','changed_by':'someone'}],"
            + "'warnings':[{'code':'spec-number-missing','subject':'alpha','message':'no number'},{'code':'spec-number-missing','subject':'zeta','message':'no number'},{'code':'status-missing','subject':'zeta','message':'no status line; shown as Draft'}]}"
            + "\n").Replace('\'', '"');

        Assert.Equal(expected, ColonyJson.Write(Unordered));
    }

    [Fact]
    public void Pretty_output_is_indented_with_LF_only_and_holds_the_same_document()
    {
        var pretty = ColonyJson.Write(Unordered, pretty: true);

        Assert.DoesNotContain('\r', pretty);
        Assert.StartsWith("{\n  \"model_version\": 1,\n  \"features\": [\n    {\n      \"id\": \"001-a\",", pretty);
        Assert.EndsWith("}\n", pretty);
        var compact = System.Text.Json.Nodes.JsonNode.Parse(ColonyJson.Write(Unordered));
        Assert.True(System.Text.Json.Nodes.JsonNode.DeepEquals(compact, System.Text.Json.Nodes.JsonNode.Parse(pretty)));
    }

    [Fact]
    public void Ordered_colony_keeps_the_same_items_in_the_fixed_order()
    {
        var ordered = Unordered.Ordered();

        Assert.Equal(["001-a", "002-b", "alpha", "zeta"], ordered.Features.Select(f => f.Id));
        Assert.Equal(["Hodor", "Picard"], ordered.Agents.Select(a => a.Name));
        Assert.Equal(["first \"quoted\"", "second"], ordered.Messages.Select(m => m.Text));
    }
}
