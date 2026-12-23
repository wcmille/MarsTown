using MarsTown.Game.Menu;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests.Menu;

/// <summary>016 T055, T060 (FR-034, US1 sc.7): left clicks reach the menu from the window's input queue, so a fast click opens it.</summary>
public sealed class MenuFastClickTests
{
    private static readonly SceneSize Size = SceneSize.Default;

    private readonly InputQueue queue = new();
    private readonly PointerInput pointer;
    private readonly MapSession map = new(() => new ColonySnapshot("{}", "[]")) { ShowRotateButtons = true };
    private readonly ProjectMenu menu;

    public MenuFastClickTests()
    {
        pointer = new PointerInput(queue);
        map.Update(TimeSpan.Zero, focused: true);
        var fs = new MemoryFileSystem();
        foreach (var name in new[] { "Alpha", "Beta" })
        {
            fs.AddFile($@"C:\GitProjects\{name}\.git\HEAD", "ref");
            fs.AddDirectory($@"C:\GitProjects\{name}\specs");
        }

        var host = new ProjectHost(@"C:\GitProjects\Alpha", new ProjectSession(map, null));
        var settings = new MenuSettings(new CountingSettings(), null);
        var controller = new ProjectMenuController(new GameMenuSource(settings, fs, host, _ => throw new ProjectNotUsableException("no")));
        var steps = new SwitchSteps(
            p => new ProjectCandidate("Beta", p, false, ProjectSetup.Ready),
            _ => throw new ProjectNotUsableException("no"),
            _ => throw new InvalidOperationException(),
            _ => { },
            _ => throw new InvalidOperationException());
        menu = new ProjectMenu(host, controller, new ProjectSwitcher(host, settings, steps));
    }

    private static Point2 Center(Bounds b) => new((b.Left + b.Right) / 2, (b.Top + b.Bottom) / 2);

    /// <summary>A left press and release queued between two updates, played as the window plays them.</summary>
    private void FastClick(Point2 at, TimeSpan now)
    {
        queue.Add(new PointerEvent(PointerKind.Down, MouseButton.Left, at));
        queue.Add(new PointerEvent(PointerKind.Up, MouseButton.Left, at));
        pointer.Apply(map, point => menu.Click(point, now), active: true);
    }

    [Fact]
    public void Us1_sc7_a_press_and_release_on_the_button_between_two_updates_opens_the_dialog()
    {
        FastClick(Center(MenuLayout.Button(Size)), TimeSpan.Zero);

        Assert.True(menu.Controller.IsOpen);
    }

    [Fact]
    public void A_fast_click_off_the_button_leaves_the_menu_closed_and_one_on_a_rotate_button_turns_the_map()
    {
        FastClick(new Point2(600, 300), TimeSpan.Zero);
        FastClick(new Point2(1250, 600), TimeSpan.FromSeconds(1));

        Assert.False(menu.Controller.IsOpen);
        Assert.Equal(1, map.Heading);
    }

    [Fact]
    public void Two_fast_clicks_on_a_row_within_400_ms_are_a_double_click_and_further_apart_two_clicks()
    {
        FastClick(Center(MenuLayout.Button(Size)), TimeSpan.Zero);
        var beta = Center(MenuLayout.Row(Size, 1));

        FastClick(beta, TimeSpan.FromSeconds(1));
        FastClick(beta, TimeSpan.FromMilliseconds(1500));
        Assert.Equal((MenuMode.List, 1), (menu.Controller.State.Mode, menu.Controller.State.Selected));

        FastClick(beta, TimeSpan.FromMilliseconds(1800));
        Assert.Equal(MenuMode.Confirm, menu.Controller.State.Mode);
    }
}
