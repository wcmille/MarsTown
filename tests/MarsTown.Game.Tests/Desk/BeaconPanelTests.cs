using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// 006 T044 (US6 sc.2, sc.3, FR-018, D1, beacons.png panels 4 and 5): the list panel is an overlay over the dimmed map,
/// drawn from the desk JSON only: a strip with every kind's shape and count (the selected one boxed), the list of the
/// selected kind with the desk's texts, the selected item's buttons, the confirmation, "Nothing is waiting" and a close mark.
/// </summary>
public class BeaconPanelTests
{
    internal const string Waiting = """
        {"nothing_waiting":false,"notes":[],"beacons":[
          {"kind":"draft-spec","place":"data-core","label":"Draft specs awaiting Planned","count":2,"items":[
            {"ref":"004-map-ui-shell","subject":"004-map-ui-shell","raised_by":"Scrooge","raised_at":"2026-12-16T09:00:00.000Z","deferred":false,"text":"Map, UI shell and Watney's data core","note":null},
            {"ref":"006-colony-center-desk","subject":"006-colony-center-desk","raised_by":"spec file","raised_at":null,"deferred":false,"text":"Colony center desk","note":"no **Status**: line in spec.md; shown as Draft"}]},
          {"kind":"question","place":"data-core","label":"Questions from agents","count":1,"items":[
            {"ref":"7","subject":"Which of A or B for the sync tool?","raised_by":"Hodor","raised_at":"2026-12-16T10:42:00.000Z","deferred":false,"text":"Which of A or B for the sync tool?","note":null}]},
          {"kind":"merge","place":"data-core","label":"Branches awaiting a merge decision","count":2,"items":[
            {"ref":"9","subject":"hodor/002-colony-store","raised_by":"Picard","raised_at":"2026-12-16T09:20:00.000Z","deferred":false,"text":"hodor/002-colony-store","note":null},
            {"ref":"11","subject":"hodor/005-agent-presence","raised_by":"Picard","raised_at":"2026-12-16T09:30:00.000Z","deferred":true,"text":"hodor/005-agent-presence","note":null}]},
          {"kind":"xavier-suggestion","place":"review-office","label":"Xavier: 2","count":2,"items":[
            {"ref":"S-1","subject":"Give Floyd a shorter report line","raised_by":"Xavier","raised_at":"2026-12-16T09:10:00.000Z","deferred":false,"text":"Give Floyd a shorter report line","note":null},
            {"ref":"S-2","subject":"Merge two near-equal notes files","raised_by":"Xavier","raised_at":"2026-12-16T09:20:00.000Z","deferred":false,"text":"Merge two near-equal notes files","note":null}]},
          {"kind":"scrooge-finding","place":"audit-office","label":"Scrooge: 2","count":2,"items":[
            {"ref":"F-12","subject":"004 tasks say Planned, the status line says Draft","raised_by":"Scrooge","raised_at":"2026-12-16T09:00:00.000Z","deferred":false,"text":"004 tasks say Planned, the status line says Draft","note":"needs a decision"},
            {"ref":"F-15","subject":"roadmap lists 011 before 010","raised_by":"Scrooge","raised_at":"2026-12-16T09:05:00.000Z","deferred":false,"text":"roadmap lists 011 before 010","note":null}]}]}
        """;

    internal const string Empty = """{"nothing_waiting":true,"notes":[],"beacons":[]}""";

    /// <summary>The game's beacon kinds, whose actions the selected item's buttons show.</summary>
    internal static readonly BeaconKinds Kinds = new(Composition.ComposedFolder.BeaconsOf());

    internal static Scene.Scene Build(string desk, BeaconPanelState? state = null, SceneSize? size = null) =>
        BeaconPanel.Build(JsonNode.Parse(desk)!, state ?? new BeaconPanelState(), size ?? SceneSize.Default, Kinds);

    private static List<string> Texts(Scene.Scene scene) => [.. scene.Primitives.OfType<TextPrimitive>().Select(t => t.Text)];

    [Fact]
    public void The_map_behind_is_dimmed_and_the_panel_is_centered()
    {
        var scene = Build(Waiting);

        var dim = Assert.IsType<PolygonPrimitive>(scene.Primitives[0]);
        Assert.Equal(("dim", Fill.Solid), (dim.Part, dim.Fill));
        Assert.True(dim.Color.A is > 0 and < 255, "the map shows through");
        Assert.Equal([new Point2(0, 0), new Point2(1280, 0), new Point2(1280, 720), new Point2(0, 720)], dim.Points);
        var box = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "panel_box");
        Assert.Equal(640, (box.Points.Min(p => p.X) + box.Points.Max(p => p.X)) / 2);
    }

    [Fact]
    public void The_strip_shows_every_kind_with_its_shape_and_count_and_boxes_the_selected_one()
    {
        var scene = Build(Waiting, new BeaconPanelState(OpenKind: "merge"));

        var shapes = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "strip_beacon").ToList();
        Assert.Equal(["strip:draft-spec", "strip:question", "strip:merge", "strip:xavier-suggestion", "strip:scrooge-finding"], shapes.Select(s => s.ObjectId));
        Assert.Equal([4, 16, 6, 5, 3], shapes.Select(s => s.Points.Count));
        Assert.Equal(["2", "1", "2", "2", "2"], scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "strip_count").Select(t => t.Text));
        Assert.Equal("strip:merge", Assert.Single(scene.Primitives.OfType<PolygonPrimitive>(), p => p.Part == "strip_selected").ObjectId);
    }

    [Fact]
    public void With_no_kind_chosen_the_first_list_is_open_with_the_desks_texts()
    {
        var texts = Texts(Build(Waiting));

        Assert.Contains(DeskTexts.Header("draft-spec", "Draft specs awaiting Planned", 2), texts);
        Assert.Equal("Draft specs awaiting Planned (2)", DeskTexts.Header("draft-spec", "Draft specs awaiting Planned", 2));
        Assert.Contains("004-map-ui-shell", texts);
        Assert.Contains("raised by Scrooge - 2026-12-16 09:00", texts);
        Assert.Contains("raised by spec file", texts);
        Assert.Contains("Note: no **Status**: line in spec.md; shown as Draft", texts);
        Assert.DoesNotContain("hodor/002-colony-store", texts);
    }

    [Fact]
    public void A_deferred_item_is_marked_in_text_and_by_a_dashed_outline()
    {
        var scene = Build(Waiting, new BeaconPanelState(OpenKind: "merge"));

        Assert.Contains("DEFERRED - raised by Picard - 2026-12-16 09:30", Texts(scene));
        var boxes = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "item_box").ToList();
        Assert.Equal([false, true], boxes.Select(b => b.Dashed));
    }

    [Fact]
    public void A_selected_merge_shows_its_full_text_and_three_buttons_and_a_question_the_answer_hint()
    {
        var merge = Build(Waiting, new BeaconPanelState(OpenKind: "merge", SelectedRef: "9"));
        var question = Build(Waiting, new BeaconPanelState(OpenKind: "question", SelectedRef: "7"));

        Assert.Equal(["action:approve:9", "action:reject:9", "action:defer:9"], merge.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "item_button_box").Select(p => p.ObjectId));
        Assert.Equal(["Approve", "Reject", "Defer"], merge.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "item_button").Select(t => t.Text));
        Assert.DoesNotContain(question.Primitives, p => p.Part == "item_button_box");
        Assert.Contains(DeskTexts.AnswerHint, Texts(question));
    }

    [Fact]
    public void Scrooge_findings_list_every_finding_and_mark_the_one_that_needs_a_decision()
    {
        var texts = Texts(Build(Waiting, new BeaconPanelState(OpenKind: "scrooge-finding")));

        Assert.Contains("Scrooge findings (2)", texts);
        Assert.Contains("! 004 tasks say Planned, the status line says Draft", texts);
        Assert.Contains("roadmap lists 011 before 010", texts);
        Assert.Contains("Note: needs a decision", texts);
    }

    [Fact]
    public void Xavier_suggestions_are_listed_under_their_title()
    {
        var texts = Texts(Build(Waiting, new BeaconPanelState(OpenKind: "xavier-suggestion")));

        Assert.Contains("Xavier suggestions (2)", texts);
        Assert.Contains("Give Floyd a shorter report line", texts);
        Assert.Contains("raised by Xavier - 2026-12-16 09:10", texts);
    }

    [Fact]
    public void The_confirmation_names_what_will_change_with_Confirm_and_Cancel()
    {
        var scene = Build(Waiting, new BeaconPanelState(Confirmation: "mark 004-map-ui-shell Planned? Its status line changes to Planned; Picard commits it."));

        Assert.Contains(Texts(scene), t => t.Contains("mark 004-map-ui-shell Planned?", StringComparison.Ordinal));
        Assert.Equal(["dialog:confirm", "dialog:cancel"], scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "dialog_button_box").Select(p => p.ObjectId));
        Assert.True(scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "dialog_box").Dashed);
    }

    [Fact]
    public void With_nothing_waiting_the_panel_says_so_and_has_a_close_mark()
    {
        var scene = Build(Empty);

        Assert.Contains(DeskTexts.NothingWaiting, Texts(scene));
        Assert.Contains(scene.Primitives.OfType<PolygonPrimitive>(), p => p.ObjectId == "panel:close" && p.Part == "close_box");
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "strip_beacon");
    }

    [Fact]
    public void The_panel_draws_no_room_desk_wall_screens_or_desk_label()
    {
        var scene = Build(Waiting);

        Assert.DoesNotContain(scene.Primitives, p => p.Part is "desk_top" or "desk_front" or "desk_label" or "beacon_stem");
        Assert.DoesNotContain("Colony center - the developer's desk", Texts(scene));
        Assert.DoesNotContain("Colony center desk", Texts(scene));
    }

    [Fact]
    public void Notes_about_missing_data_are_shown()
    {
        var texts = Texts(Build("""{"nothing_waiting":true,"notes":["the colony data is missing: questions and merge decisions cannot be shown"],"beacons":[]}"""));

        Assert.Contains(texts, t => t.StartsWith("the colony data is missing", StringComparison.Ordinal));
    }

    [Fact]
    public void The_panel_fits_the_smallest_window_and_is_a_pure_function()
    {
        var scene = Build(Waiting, size: new SceneSize(640, 480));

        var box = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "panel_box");
        Assert.True(box.Points.Min(p => p.X) >= 0 && box.Points.Max(p => p.X) <= 640 && box.Points.Min(p => p.Y) >= 0 && box.Points.Max(p => p.Y) <= 480);
        Assert.Equal(Build(Waiting), Build(Waiting));
    }

    [Theory]
    [InlineData(29, "ab...")]
    [InlineData(17, "abc")]
    [InlineData(4, "")]
    public void An_item_line_keeps_every_character_that_fits_its_width(int width, string subject)
    {
        // Issue 13: the desk cuts by the shared rule; 5 characters measure 29 pixels, so 29 holds "ab...".
        var item = JsonNode.Parse("""{"ref":"1","subject":"abcdefgh","raised_by":"Hodor","raised_at":null,"text":"t","note":null}""")!.AsObject();

        var lines = DeskTexts.ItemLines(item, false, "question", width);

        Assert.Equal(subject, lines.Single(l => l.Part == "item_subject").Text);
    }

    [Fact]
    public void An_item_without_a_ref_is_not_treated_as_selected()
    {
        const string noRef = """
            {"nothing_waiting":false,"notes":[],"beacons":[
              {"kind":"draft-spec","place":"data-core","label":"Draft specs awaiting Planned","count":1,"items":[
                {"ref":null,"subject":"004-map-ui-shell","raised_by":"Scrooge","raised_at":null,"deferred":false,"text":"Full body text","note":null}]}]}
            """;

        var scene = Build(noRef);

        Assert.DoesNotContain(scene.Primitives, p => p.Part == "item_button_box");
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "item_full_text");
    }
}
