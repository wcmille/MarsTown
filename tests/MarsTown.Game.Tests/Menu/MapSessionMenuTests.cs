using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests.Menu;

/// <summary>016 T037 (FR-004, FR-023): the session draws the menu it is given, ignores the map while the dialog is open, and shows notes from Watney.</summary>
public sealed class MapSessionMenuTests
{
    private static readonly MenuState Open = new(MenuMode.List, [new MenuRow("Beta", MenuRowState.Ready, false, false)], 0, 0, null, @"C:\GitProjects", null, [], true, false);

    private static MapSession Session()
    {
        var colony = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"));
        var session = new MapSession(() => new ColonySnapshot(colony, "{\"rows\":[]}"));
        session.Update(TimeSpan.Zero, focused: false);
        return session;
    }

    [Fact]
    public void A_closed_menu_draws_the_button_and_no_dialog_and_an_open_one_draws_the_dialog_on_top()
    {
        var session = Session();
        Assert.DoesNotContain(session.Scene.Primitives, p => p.Kind == MenuLayout.Kind);

        session.Menu = MenuState.Closed(@"C:\GitProjects");
        Assert.Contains(session.Scene.Primitives, p => p.Part == "menu_button");
        Assert.DoesNotContain(session.Scene.Primitives, p => p.Part == "menu_dialog");

        session.Menu = Open;
        Assert.Equal("menu_cancel_text", session.Scene.Primitives[^1].Part);
    }

    [Fact]
    public void The_menu_survives_the_refresh()
    {
        var session = Session();
        session.Menu = Open;

        session.Update(TimeSpan.FromSeconds(5), focused: false);

        Assert.Contains(session.Scene.Primitives, p => p.Part == "menu_dialog");
    }

    [Fact]
    public void While_the_dialog_is_open_the_map_ignores_hover_the_wheel_and_drags()
    {
        var session = Session();
        var building = session.Scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId.StartsWith("building:", StringComparison.Ordinal));
        var over = building.Points[0];
        session.Menu = Open;
        var camera = session.Camera;

        session.Wheel(3, new Point2(600, 300));
        session.BeginDrag(MouseButton.Middle, new Point2(100, 100));
        session.DragTo(new Point2(300, 300));

        Assert.Equal(camera, session.Camera);
        Assert.Same(session.Scene, session.SceneAt(over));
        Assert.True(session.MenuOpen);
    }

    [Fact]
    public void A_note_shows_in_the_ticker_from_Watney()
    {
        var session = Session();

        session.AddNote("Opened project Beta.");

        var source = session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_source").Select(t => t.Text).Last();
        var text = session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text).Last();
        Assert.Equal(("WATNEY", "Opened project Beta."), (source, text));
    }
}
