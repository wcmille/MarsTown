using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests.Floyd;

public sealed class MapSessionKeyGuardTests
{
    private static readonly MenuState OpenMenu = new(
        MenuMode.List,
        [new MenuRow("Beta", MenuRowState.Ready, false, false)],
        0,
        0,
        null,
        @"C:\GitProjects",
        null,
        [],
        true,
        false);

    private static MapSession CreateSession()
    {
        var colony = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"));
        var session = new MapSession(() => new ColonySnapshot(colony, "{\"rows\":[]}"));
        session.Update(TimeSpan.Zero, focused: false);
        return session;
    }

    [Fact]
    public void Arrow_keys_do_not_pan_while_desk_or_menu_is_open()
    {
        var session = CreateSession();
        var startCamera = session.Camera;

        session.DeskOpen = true;
        session.Key(Direction.Right);
        session.Key(Direction.Down);
        Assert.Equal(startCamera, session.Camera);

        session.DeskOpen = false;
        session.Menu = OpenMenu;
        session.Key(Direction.Left);
        session.Key(Direction.Up);
        Assert.Equal(startCamera, session.Camera);
    }
}
