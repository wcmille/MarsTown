using MarsTown.Game.Desk;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// T024 golden images of the desk panel. The candidates wait in Golden/candidates/ for the developer's approval;
/// their tests are skipped by name until each image is approved and moved up into Golden/.
/// </summary>
public class DeskPanelGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";

    internal static readonly Dictionary<string, (string Desk, DeskPanelState State)> Images = new()
    {
        ["desk-beacons"] = (DeskPanelTests.Waiting, new DeskPanelState()),
        ["desk-open-list"] = (DeskPanelTests.Waiting, new DeskPanelState(OpenKind: "merge")),
        ["desk-empty"] = (DeskPanelTests.Empty, new DeskPanelState()),
        ["desk-confirmation"] = (DeskPanelTests.Waiting, new DeskPanelState(Confirmation: "mark 004-map-ui-shell Planned? Its status line changes to Planned; Picard commits it.")),
    };

    internal static byte[] Render(string name)
    {
        var (desk, state) = Images[name];
        return SceneImage.Png(DeskPanelTests.Build(desk, state));
    }

    [Fact(Skip = Awaiting + "desk-beacons.png")]
    public void Beacons_with_counts_and_the_first_list_match_the_approved_golden() => GoldenTests.CompareWithGolden("desk-beacons", Render("desk-beacons"));

    [Fact(Skip = Awaiting + "desk-open-list.png")]
    public void An_open_list_with_a_deferred_item_matches_the_approved_golden() => GoldenTests.CompareWithGolden("desk-open-list", Render("desk-open-list"));

    [Fact(Skip = Awaiting + "desk-empty.png")]
    public void The_empty_desk_matches_the_approved_golden() => GoldenTests.CompareWithGolden("desk-empty", Render("desk-empty"));

    [Fact(Skip = Awaiting + "desk-confirmation.png")]
    public void The_confirmation_dialog_matches_the_approved_golden() => GoldenTests.CompareWithGolden("desk-confirmation", Render("desk-confirmation"));

    [Fact]
    public void The_desk_panel_renders_identically_twice()
    {
        Assert.Equal(Render("desk-beacons"), Render("desk-beacons"));
    }
}
