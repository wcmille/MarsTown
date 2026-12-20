using MarsTown.Game.Menu;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Scene;
using MarsTown.Scene.Menu;
using MarsTown.Store;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game.Tests.Menu;

/// <summary>016 T037 (FR-004, FR-021, D18, D11): the confirmation lines, the window's keys, the actions and the menu drawn fixed on the screen.</summary>
public sealed class MenuWiringTests
{
    private const string Beta = @"C:\GitProjects\Beta";

    private static ProvisioningPlan Plan(params ProvisioningItem[] items) => new(Beta, new RepositoryInfo(Beta + @"\.git", Beta, "main"), items);

    [Fact]
    public void The_confirmation_lists_one_line_per_missing_item_with_its_path()
    {
        var lines = SetupList.Lines(Plan(
            new ProvisioningItem("P8", ".marstown", ItemMode.Folder, ItemState.Missing, null),
            new ProvisioningItem("P8", "docs", ItemMode.Folder, ItemState.Present, "exists"),
            new ProvisioningItem("P1", ".claude/agents/picard.md", ItemMode.Create, ItemState.Missing, null),
            new ProvisioningItem("P2", "docs/Characters.md", ItemMode.Create, ItemState.Present, "exists"),
            new ProvisioningItem("P7", ".gitignore", ItemMode.Check, ItemState.NeedsManual, "add to .gitignore: dev_tools/"),
            new ProvisioningItem("P11", ".marstown/manifest.json", ItemMode.Manifest, ItemState.Missing, null),
            new ProvisioningItem("P9", Beta + @"\.git\marstown\colony.db", ItemMode.EnsureStore, ItemState.Missing, null)));

        Assert.Equal(
            [
                "create folder .marstown",
                "create .claude/agents/picard.md",
                "create .marstown/manifest.json (the list of what MarsTown added)",
                "create the colony database in the repository's git folder",
            ],
            lines);
    }

    [Fact]
    public void An_older_database_is_named_as_an_update_and_a_plan_with_nothing_missing_has_no_lines()
    {
        Assert.Equal(["update the colony database to the current schema"], SetupList.Lines(Plan(new ProvisioningItem("P9", "db", ItemMode.EnsureStore, ItemState.Outdated, null))));
        Assert.Empty(SetupList.Lines(Plan(new ProvisioningItem("P1", ".claude/agents/picard.md", ItemMode.Create, ItemState.Present, "exists"))));
    }

    [Fact]
    public void The_hook_files_are_named_with_what_they_do_only_when_the_plan_has_them()
    {
        var lines = SetupList.Lines(Plan(
            new ProvisioningItem("P12", ".marstown/tools/marstown-hook.ps1", ItemMode.Create, ItemState.Missing, null),
            new ProvisioningItem("P13", ".claude/settings.local.json", ItemMode.Create, ItemState.Missing, null)));

        Assert.Contains("create .marstown/tools/marstown-hook.ps1", lines);
        Assert.Contains("create .claude/settings.local.json", lines);
        var note = string.Join(' ', lines.SkipWhile(l => l.Length > 0 && !l.StartsWith("The hook", StringComparison.Ordinal)));
        Assert.Contains(".marstown/tools/marstown-hook.ps1", note, StringComparison.Ordinal);
        Assert.Contains(".claude/settings.local.json", note, StringComparison.Ordinal);
        Assert.Contains("report to MarsTown automatically", note, StringComparison.Ordinal);
        Assert.DoesNotContain(SetupList.Lines(Plan(new ProvisioningItem("P5", ".marstown/tools/marstown.ps1", ItemMode.Create, ItemState.Missing, null))), l => l.Contains("hook", StringComparison.Ordinal));
    }

    [Fact]
    public void The_menu_source_lists_the_root_and_turns_an_unusable_folder_into_one_line()
    {
        var fs = new MemoryFileSystem();
        fs.AddFile(@"C:\GitProjects\Alpha\.git\HEAD", "ref");
        fs.AddDirectory(@"C:\GitProjects\Alpha\specs");
        var host = new ProjectHost(@"C:\GitProjects\Alpha", new ProjectSession(new MapSession(() => new ColonySnapshot("{}", "{}")), null));
        var source = new GameMenuSource(new MenuSettings(new CountingSettings(), null), fs, host, _ => throw new ProjectNotUsableException("'Beta' has no specs folder"));

        var listing = source.List();

        Assert.Equal(["Alpha"], listing.Discovery.Projects.Select(p => p.Name));
        Assert.Equal((@"C:\GitProjects", @"C:\GitProjects\Alpha"), (listing.Root, listing.Current));
        var setup = source.SetupLines(Beta);
        Assert.Empty(setup.Lines);
        Assert.Equal("MarsTown cannot set this folder up: 'Beta' has no specs folder", setup.Error);
    }

    [Fact]
    public void An_unusable_folder_error_disables_ok_and_does_not_switch()
    {
        var fs = new MemoryFileSystem();
        fs.AddFile(@"C:\GitProjects\Alpha\.git\HEAD", "ref");
        fs.AddDirectory(@"C:\GitProjects\Alpha\specs");
        fs.AddFile(Beta + @"\.git\HEAD", "ref");
        fs.AddDirectory(Beta + @"\specs");
        var host = new ProjectHost(@"C:\GitProjects\Alpha", new ProjectSession(new MapSession(() => new ColonySnapshot("{}", "{}")), null));
        var source = new GameMenuSource(new MenuSettings(new CountingSettings(), null), fs, host, _ => throw new ProjectNotUsableException("'Beta' has no specs folder"));
        var controller = new ProjectMenuController(source);

        controller.Open();
        controller.Key(MenuKey.Down);
        var okAction = controller.Key(MenuKey.Enter);

        Assert.Equal(MenuAction.None, okAction);
        Assert.Equal(MenuMode.Confirm, controller.State.Mode);
        Assert.False(controller.State.OkEnabled);
        Assert.Equal(["MarsTown cannot set this folder up: 'Beta' has no specs folder"], controller.State.SetupItems);
        Assert.Equal(MenuAction.None, controller.Key(MenuKey.Enter));
    }

    [Theory]
    [InlineData(Keys.Up, MenuKey.Up)]
    [InlineData(Keys.Down, MenuKey.Down)]
    [InlineData(Keys.Home, MenuKey.Home)]
    [InlineData(Keys.End, MenuKey.End)]
    [InlineData(Keys.PageUp, MenuKey.PageUp)]
    [InlineData(Keys.PageDown, MenuKey.PageDown)]
    [InlineData(Keys.Enter, MenuKey.Enter)]
    [InlineData(Keys.Escape, MenuKey.Escape)]
    [InlineData(Keys.F2, MenuKey.F2)]
    public void The_window_keys_map_to_menu_keys(Keys key, MenuKey expected)
    {
        Assert.Equal(expected, ProjectMenu.KeyFor(key));
        Assert.Null(ProjectMenu.KeyFor(Keys.B));
    }

    [Fact]
    public void A_close_with_a_line_notes_it_and_a_switch_runs_the_switcher_and_the_session_draws_the_controllers_state()
    {
        var map = new MapSession(() => new ColonySnapshot("{}", "{}"));
        var host = new ProjectHost(@"C:\GitProjects\Alpha", new ProjectSession(map, null));
        var switched = new List<(string, bool)>();
        var steps = new SwitchSteps(p => new ProjectCandidate("Beta", p, false, ProjectSetup.Ready), p => throw new ProjectNotUsableException("no"), p => throw new InvalidOperationException(), p => { }, p => throw new InvalidOperationException());
        var controller = new ProjectMenuController(new GameMenuSource(new MenuSettings(new CountingSettings(), null), new MemoryFileSystem(), host, _ => throw new ProjectNotUsableException("no")));
        var menu = new ProjectMenu(host, controller, new ProjectSwitcher(host, new MenuSettings(new CountingSettings(), null), steps));

        menu.Do(new MenuAction.Close("Already using project Alpha."));
        menu.Do(new MenuAction.Switch(Beta, false));
        controller.Key(MenuKey.F2);
        menu.Show();

        map.Update(TimeSpan.Zero, focused: true);
        var texts = map.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text).ToList();
        Assert.Contains("Already using project Alpha.", texts);
        Assert.Contains("Could not open project Beta: no. Still using Alpha.", texts);
        Assert.Equal(controller.State, map.Menu);
        Assert.True(map.MenuOpen);
    }

    [Fact]
    public void The_menu_stays_fixed_on_the_screen_when_the_camera_moves()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty, [], null, Scene.Sprites.EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { ProjectMenu = MenuState.Closed("") });
        var camera = Camera.Default.Pan(Direction.Left).Pan(Direction.Up);

        var moved = OffscreenRenderer.Render(SceneBuilder.Width, SceneBuilder.Height, d => PrimitiveRenderer.Draw(d, scene, camera));
        var still = OffscreenRenderer.Render(SceneBuilder.Width, SceneBuilder.Height, d => PrimitiveRenderer.Draw(d, scene, Camera.Default));

        var bar = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.Part == "menu_bar").Points[0];
        Assert.Equal(still.Pixel(bar.X + 2, bar.Y + 1), moved.Pixel(bar.X + 2, bar.Y + 1));
        Assert.Equal((Palette.LabelText.R, Palette.LabelText.G, Palette.LabelText.B, (byte)255), moved.Pixel(bar.X + 2, bar.Y + 1));
    }
}
