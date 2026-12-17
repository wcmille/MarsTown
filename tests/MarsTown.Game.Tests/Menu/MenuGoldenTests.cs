using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests.Menu;

/// <summary>
/// 016 T040 (SC-005, SC-008, R11): the menu button and the project dialog, rendered through <see cref="SceneImage"/>.
/// Each image is a candidate in Golden/candidates/ until it is promoted (optimistic image policy); its test is skipped
/// by name until then. No approved golden changes: the menu is off by default (D12).
/// </summary>
public class MenuGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";
    private const string Root = @"C:\GitProjects";

    private static readonly TickerLine[] Lines =
    [
        new("Hodor", "2026-12-16T10:00:00Z", "Hodor started work on feature 016-center-menu", false),
        new(Ticker.Watney, "2026-12-16T10:05:00Z", "Opened project MarsTown.", true),
    ];

    private static readonly MenuRow[] Four =
    [
        new("MarsTown", MenuRowState.Ready, false, true),
        new("Starcross", MenuRowState.NeedsSetup, false, false),
        new("notes", MenuRowState.NoSpecs, false, false),
        new("MarsTown-wt", MenuRowState.Ready, true, false),
    ];

    private static Scene.Scene Build(MenuState menu, SceneSize size) =>
        SceneBuilder.Build(ColonyReader.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"))), Lines, null, Scene.Sprites.EmptySpriteSet.Instance, size, new SceneOptions { ProjectMenu = menu });

    private static byte[] Png(MenuState menu, SceneSize size)
    {
        var scene = Build(menu, size);
        var camera = Camera.Default.Resize(new Bounds(0, 0, SceneBuilder.Width, SceneBuilder.Height - SceneBuilder.TickerStripHeight), scene.MapArea);
        return SceneImage.Png(scene, camera);
    }

    private static MenuState List(IReadOnlyList<MenuRow> rows, int selected, string? message = null) =>
        new(MenuMode.List, rows, selected, 0, @"C:\GitProjects\MarsTown", Root, message, [], selected >= 0, false);

    internal static readonly Dictionary<string, Func<byte[]>> Images = new()
    {
        ["menu-button"] = () => Png(MenuState.Closed(Root) with { ButtonHover = true }, SceneSize.Default),
        ["menu-dialog"] = () => Png(List(Four, 1), SceneSize.Default),
        ["menu-dialog-empty"] = () => Png(List([], -1, @"No git projects were found in C:\GitProjects."), SceneSize.Default),
        ["menu-dialog-confirm"] = () => Png(List(Four, 1) with
        {
            Mode = MenuMode.Confirm,
            SetupItems =
            [
                "create folder .marstown",
                "create .claude/agents/picard.md",
                "create .marstown/tools/marstown.ps1",
                "create .marstown/manifest.json (the list of what MarsTown added)",
                "create the colony database in the repository's git folder",
            ],
        }, SceneSize.Default),
        ["menu-dialog-640"] = () => Png(List(Four, 1), new SceneSize(640, 480)),
    };

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact(Skip = Awaiting)]
    public void The_menu_button_with_its_hover_and_the_shifted_log_match_the_approved_golden() => Compare("menu-button");

    [Fact(Skip = Awaiting)]
    public void The_dialog_with_four_projects_one_current_and_one_selected_matches_the_approved_golden() => Compare("menu-dialog");

    [Fact(Skip = Awaiting)]
    public void The_empty_dialog_with_its_message_and_a_disabled_ok_matches_the_approved_golden() => Compare("menu-dialog-empty");

    [Fact(Skip = Awaiting)]
    public void The_setup_confirmation_matches_the_approved_golden() => Compare("menu-dialog-confirm");

    [Fact(Skip = Awaiting)]
    public void The_dialog_at_640_by_480_matches_the_approved_golden() => Compare("menu-dialog-640");

    [Fact]
    public void Each_render_repeats_byte_for_byte()
    {
        foreach (var (name, render) in Images)
        {
            Assert.True(render().AsSpan().SequenceEqual(render()), name + " differs between two renders");
        }
    }
}
