using MarsTown.Game.Desk;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// T024 golden images of the desk panel, approved by the developer on 2026-12-16 (relayed by Picard) and kept in
/// Golden/.
/// </summary>
public class DeskPanelGoldenTests
{
    internal static readonly Dictionary<string, (string Desk, DeskPanelState State)> Images = new()
    {
        ["desk-beacons"] = (DeskPanelTests.Waiting, new DeskPanelState()),
        ["desk-open-list"] = (DeskPanelTests.Waiting, new DeskPanelState(OpenKind: "merge")),
        ["desk-empty"] = (DeskPanelTests.Empty, new DeskPanelState()),
        ["desk-selected"] = (DeskPanelTests.Waiting, new DeskPanelState(OpenKind: "merge", SelectedRef: "9")),
        ["desk-confirmation"] = (DeskPanelTests.Waiting, new DeskPanelState(Confirmation: "mark 004-map-ui-shell Planned? Its status line changes to Planned; Picard commits it.")),
    };

    internal static byte[] Render(string name)
    {
        var (desk, state) = Images[name];
        return SceneImage.Png(DeskPanelTests.Build(desk, state));
    }

    [Fact]
    public void Beacons_with_counts_and_the_first_list_match_the_approved_golden() => GoldenTests.CompareWithGolden("desk-beacons", Render("desk-beacons"));

    [Fact]
    public void An_open_list_with_a_deferred_item_matches_the_approved_golden() => GoldenTests.CompareWithGolden("desk-open-list", Render("desk-open-list"));

    [Fact]
    public void The_empty_desk_matches_the_approved_golden() => GoldenTests.CompareWithGolden("desk-empty", Render("desk-empty"));

    [Fact]
    public void The_confirmation_dialog_matches_the_approved_golden() => GoldenTests.CompareWithGolden("desk-confirmation", Render("desk-confirmation"));

    [Fact(Skip = "awaiting developer approval of the candidate image in Golden/candidates/desk-selected.png")]
    public void A_selected_item_with_its_action_buttons_matches_the_approved_golden() => GoldenTests.CompareWithGolden("desk-selected", Render("desk-selected"));

    [Fact]
    public void The_desk_panel_renders_identically_twice()
    {
        Assert.Equal(Render("desk-beacons"), Render("desk-beacons"));
    }
}
