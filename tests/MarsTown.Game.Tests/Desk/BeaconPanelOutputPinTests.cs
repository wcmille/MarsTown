using System.Security.Cryptography;
using System.Text;
using MarsTown.Game.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// Pins the list panel's whole draw list (ids, parts, points, colors, texts) for each kind open, each kind with its
/// first item selected, a confirmation, nothing waiting and the smallest window, so moving the panel's id formats,
/// buttons or kind lookups keeps every primitive. A failure names the state that changed.
/// </summary>
public class BeaconPanelOutputPinTests
{
    private static readonly Dictionary<string, string> Pinned = new()
    {
        ["first"] = "33fe40e3c37f979c",
        ["draft-spec"] = "36e80a940a460285",
        ["first-selected"] = "36e80a940a460285",
        ["question"] = "a75641a7973e3018",
        ["merge"] = "4d5654b84bb2edad",
        ["merge-deferred"] = "a5a24b44694dd336",
        ["xavier"] = "11a1c4d8491bdfa9",
        ["scrooge"] = "24b29256505c0124",
        ["unknown-kind"] = "36e80a940a460285",
        ["confirmation"] = "2d40a62eadc46eda",
        ["empty"] = "d4845ad80a61e064",
        ["small"] = "b566868d4530136f",
    };

    private static readonly Dictionary<string, (string Desk, BeaconPanelState State, SceneSize? Size)> States = new()
    {
        ["first"] = (BeaconPanelTests.Waiting, new BeaconPanelState(), null),
        ["draft-spec"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "draft-spec", SelectedRef: "004-map-ui-shell"), null),
        ["first-selected"] = (BeaconPanelTests.Waiting, new BeaconPanelState(SelectedRef: "004-map-ui-shell"), null),
        ["question"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "question", SelectedRef: "7"), null),
        ["merge"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "merge", SelectedRef: "9"), null),
        ["merge-deferred"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "merge", SelectedRef: "11"), null),
        ["xavier"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "xavier-suggestion", SelectedRef: "S-1"), null),
        ["scrooge"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "scrooge-finding", SelectedRef: "F-12"), null),
        ["unknown-kind"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "carol-list", SelectedRef: "004-map-ui-shell"), null),
        ["confirmation"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "merge", SelectedRef: "9", Confirmation: "approve hodor/002-colony-store? Picard merges it."), null),
        ["empty"] = (BeaconPanelTests.Empty, new BeaconPanelState(), null),
        ["small"] = (BeaconPanelTests.Waiting, new BeaconPanelState(OpenKind: "merge", SelectedRef: "9"), new SceneSize(640, 480)),
    };

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16].ToLowerInvariant();

    [Fact]
    public void The_panel_draws_the_same_primitives_for_every_pinned_state()
    {
        var actual = States.ToDictionary(s => s.Key, s => Hash(SceneText.Serialize(BeaconPanelTests.Build(s.Value.Desk, s.Value.State, s.Value.Size))));

        Assert.Equal(Pinned, actual);
    }
}
