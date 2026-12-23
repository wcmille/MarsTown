using MarsTown.Game.Desk;

namespace MarsTown.Game.Tests.Desk;

/// <summary>The desk JSON and beacon kinds the panel tests and the beacon golden images share (moved from BeaconPanelTests).</summary>
internal static class DeskSamples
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
}
