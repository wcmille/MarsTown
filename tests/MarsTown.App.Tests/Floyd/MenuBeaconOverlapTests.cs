using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Game.Menu;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests.Floyd;

public sealed class MenuBeaconOverlapTests
{
    private static readonly SceneSize Size = SceneSize.Default;

    private static (ProjectMenu Menu, BeaconController Beacons, MapSession Map) CreateMenuWithOpenBeacon()
    {
        var fs = new MemoryFileSystem();
        fs.AddFile(@"C:\GitProjects\Alpha\.git\HEAD", "ref");
        fs.AddDirectory(@"C:\GitProjects\Alpha\specs");

        var map = new MapSession(() => new ColonySnapshot("{}", "{}"));
        map.Update(TimeSpan.Zero, focused: true);

        var beacons = new BeaconController(() => new JsonObject(), null);
        var plaza = new PolygonPrimitive("colony-center", "colony-center", "plaza", [new(0, 0), new(100, 0), new(100, 100), new(0, 100)], Fill.Solid, Palette.Background, Palette.Background, false);
        beacons.Click(new Scene.Scene(Size.Width, Size.Height, [plaza], null), Camera.Default, new Point2(50, 50), Size);
        Assert.True(beacons.IsOpen);
        map.DeskOpen = beacons.IsOpen;

        var host = new ProjectHost(@"C:\GitProjects\Alpha", new ProjectSession(map, beacons));
        var settings = new MenuSettings(new CountingSettings(), null);
        var source = new GameMenuSource(settings, fs, host, _ => throw new ProjectNotUsableException("no"));
        var controller = new ProjectMenuController(source);
        var steps = new SwitchSteps(
            p => new ProjectCandidate("Alpha", p, false, ProjectSetup.Ready),
            _ => throw new InvalidOperationException(),
            _ => throw new InvalidOperationException(),
            _ => { },
            _ => throw new InvalidOperationException());
        var menu = new ProjectMenu(host, controller, new ProjectSwitcher(host, settings, steps));
        return (menu, beacons, map);
    }

    [Fact]
    public void Opening_the_menu_with_F2_closes_the_beacon_panel_and_clears_desk_open()
    {
        var (menu, beacons, map) = CreateMenuWithOpenBeacon();

        menu.Do(menu.Controller.Key(MenuKey.F2));

        Assert.True(menu.Controller.IsOpen);
        Assert.False(beacons.IsOpen);
        Assert.False(map.DeskOpen);
    }

    [Fact]
    public void Opening_the_menu_by_clicking_the_button_closes_the_beacon_panel_and_clears_desk_open()
    {
        var (menu, beacons, map) = CreateMenuWithOpenBeacon();
        var button = MenuLayout.Button(Size);
        var center = new Point2((button.Left + button.Right) / 2, (button.Top + button.Bottom) / 2);

        menu.Do(menu.Controller.Click(center, Size));

        Assert.True(menu.Controller.IsOpen);
        Assert.False(beacons.IsOpen);
        Assert.False(map.DeskOpen);
    }
}
