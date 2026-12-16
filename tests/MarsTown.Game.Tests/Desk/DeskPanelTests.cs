using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Desk;

/// <summary>T024 (FR-001, FR-009, FR-010, 004 FR-013, FR-016): the desk panel drawn from the desk JSON only.</summary>
public class DeskPanelTests
{
    internal const string Waiting = """
        {"nothing_waiting":false,"notes":[],"beacons":[
          {"kind":"draft-spec","label":"Draft specs awaiting Planned","count":2,"items":[
            {"ref":"004-map-ui-shell","subject":"004-map-ui-shell","raised_by":"Scrooge","raised_at":"2026-12-16T09:00:00.000Z","deferred":false,"text":"Map, UI shell and Watney's data core","note":null},
            {"ref":"006-colony-center-desk","subject":"006-colony-center-desk","raised_by":"spec file","raised_at":null,"deferred":false,"text":"Colony center desk","note":"no **Status**: line in spec.md; shown as Draft"}]},
          {"kind":"question","label":"Questions from agents","count":1,"items":[
            {"ref":"7","subject":"Which of A or B for the sync tool?","raised_by":"Hodor","raised_at":"2026-12-16T10:42:00.000Z","deferred":false,"text":"Which of A or B for the sync tool?","note":null}]},
          {"kind":"merge","label":"Branches awaiting a merge decision","count":2,"items":[
            {"ref":"9","subject":"hodor/002-colony-store","raised_by":"Picard","raised_at":"2026-12-16T09:20:00.000Z","deferred":false,"text":"hodor/002-colony-store","note":null},
            {"ref":"11","subject":"hodor/005-agent-presence","raised_by":"Picard","raised_at":"2026-12-16T09:30:00.000Z","deferred":true,"text":"hodor/005-agent-presence","note":null}]}]}
        """;

    internal const string Empty = """{"nothing_waiting":true,"notes":[],"beacons":[]}""";

    internal const string Missing = """{"nothing_waiting":true,"notes":["the colony data is missing: questions and merge decisions cannot be shown"],"beacons":[]}""";

    internal static Scene.Scene Build(string desk, DeskPanelState? state = null) => DeskPanel.Build(JsonNode.Parse(desk)!, state ?? new DeskPanelState());

    private static List<string> Texts(Scene.Scene scene) => [.. scene.Primitives.OfType<TextPrimitive>().Select(t => t.Text)];

    [Fact]
    public void Each_beacon_is_a_shape_per_kind_with_its_count_as_text()
    {
        var scene = Build(Waiting);

        var shapes = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "beacon").ToList();
        Assert.Equal(["beacon:draft-spec", "beacon:question", "beacon:merge"], shapes.Select(s => s.ObjectId));
        Assert.Equal([4, 16, 6], shapes.Select(s => s.Points.Count));
        var counts = scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "beacon_count").Select(t => t.Text);
        Assert.Equal(["2", "1", "2"], counts);
        Assert.Contains("5 items waiting", Texts(scene));
    }

    [Fact]
    public void The_first_list_is_open_by_default_and_names_each_item_who_and_when()
    {
        var texts = Texts(Build(Waiting));

        Assert.Contains("Draft specs awaiting Planned (2)", texts);
        Assert.Contains("004-map-ui-shell", texts);
        Assert.Contains("raised by Scrooge - 2026-12-16 09:00", texts);
        Assert.Contains("raised by spec file", texts);
        Assert.Contains("Note: no **Status**: line in spec.md; shown as Draft", texts);
        Assert.DoesNotContain("hodor/002-colony-store", texts);
    }

    [Fact]
    public void An_opened_list_shows_its_items_and_marks_a_deferred_one_in_text_and_outline()
    {
        var scene = Build(Waiting, new DeskPanelState(OpenKind: "merge"));

        var texts = Texts(scene);
        Assert.Contains("Branches awaiting a merge decision (2)", texts);
        Assert.Contains("DEFERRED - raised by Picard - 2026-12-16 09:30", texts);
        var deferredBox = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "item:11" && p.Part == "item_box");
        Assert.True(deferredBox.Dashed);
        Assert.False(scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "item:9" && p.Part == "item_box").Dashed);
    }

    [Fact]
    public void A_selected_item_shows_its_full_text_wrapped()
    {
        var longText = string.Concat(Enumerable.Repeat("word ", 50)).Trim();
        var desk = Waiting.Replace("\"text\":\"Which of A or B for the sync tool?\"", $"\"text\":\"{longText}\"", StringComparison.Ordinal);

        var scene = Build(desk, new DeskPanelState(OpenKind: "question", SelectedRef: "7"));

        var full = scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "item_full_text").Select(t => t.Text).ToList();
        Assert.True(full.Count > 1);
        Assert.Equal(longText, string.Join(' ', full));
        Assert.All(full, l => Assert.True(BitmapFont.Measure(l, 1).Width <= DeskPanel.ListWidth));
    }

    [Theory]
    [InlineData("draft-spec", "004-map-ui-shell", "Mark Planned")]
    [InlineData("merge", "9", "Approve,Reject,Defer")]
    public void A_selected_item_shows_its_action_buttons(string kind, string itemRef, string buttons)
    {
        var scene = Build(Waiting, new DeskPanelState(OpenKind: kind, SelectedRef: itemRef));

        var shown = scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "item_button").Select(t => t.Text);
        Assert.Equal(buttons.Split(','), shown);
        Assert.DoesNotContain(Build(Waiting, new DeskPanelState(OpenKind: kind)).Primitives, p => p.Part == "item_button");
    }

    [Fact]
    public void A_selected_question_says_how_to_answer_it()
    {
        var texts = Texts(Build(Waiting, new DeskPanelState(OpenKind: "question", SelectedRef: "7")));

        Assert.Contains("Answer with: marstown act answer-question", texts);
    }

    [Fact]
    public void The_empty_desk_says_nothing_is_waiting_and_draws_no_beacon()
    {
        var scene = Build(Empty);

        Assert.Contains(DeskPanel.NothingWaiting, Texts(scene));
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "beacon");
    }

    [Fact]
    public void A_note_from_the_desk_is_shown()
    {
        Assert.Contains("the colony data is missing: questions and merge decisions cannot be shown", Texts(Build(Missing)));
    }

    [Fact]
    public void The_confirmation_dialog_names_what_will_change_with_confirm_and_cancel()
    {
        var scene = Build(Waiting, new DeskPanelState(Confirmation: "mark 004-map-ui-shell Planned? Its status line changes to Planned; Picard commits it."));

        var texts = Texts(scene);
        Assert.Contains("Confirm", texts);
        Assert.Contains("Cancel", texts);
        var dialog = string.Join(' ', scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "dialog_text").Select(t => t.Text));
        Assert.Equal("mark 004-map-ui-shell Planned? Its status line changes to Planned; Picard commits it.", dialog);
        Assert.True(scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "dialog_box").Dashed);
    }

    [Fact]
    public void The_panel_is_a_function_of_the_desk_JSON_and_the_state()
    {
        Assert.Equal(SceneText.Serialize(Build(Waiting)), SceneText.Serialize(Build(Waiting)));
        Assert.NotEqual(SceneText.Serialize(Build(Waiting)), SceneText.Serialize(Build(Waiting, new DeskPanelState(OpenKind: "merge"))));
    }
}
