using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>004 US13: the session holds the view; turning keeps the pan limit and zoom working.</summary>
public class RotationSessionTests
{
    private readonly MapSession session = new(() => new ColonySnapshot("""{"features":[{"id":"a","tasks_done":2,"tasks_remaining":2}]}""", "[]"));

    public RotationSessionTests() => session.Update(TimeSpan.Zero, focused: true);

    private Point2 Lot() => session.Scene.Primitives.OfType<PolygonPrimitive>().First(p => p.Part == "lot").Points[0];

    [Fact]
    public void Each_step_turns_the_scene_at_once_and_8_steps_return()
    {
        var start = Lot();

        session.Rotate(1);

        Assert.Equal(1, session.Heading);
        Assert.NotEqual(start, Lot());
        for (var i = 0; i < 7; i++)
        {
            session.Rotate(1);
        }

        Assert.Equal((0, start), (session.Heading, Lot()));
        session.Rotate(-1);
        Assert.Equal(7, session.Heading);
    }

    [Fact]
    public void Us13_sc5_turning_keeps_the_board_in_reach()
    {
        for (var i = 0; i < 60; i++)
        {
            session.Key(Direction.Left);
        }

        foreach (var _ in Enumerable.Range(0, 8))
        {
            session.Rotate(1);
            var board = session.Scene.BoardBounds!.Value;
            var (left, right) = (session.Camera.ToScreen(new Point2(board.Left, board.Top)), session.Camera.ToScreen(new Point2(board.Right, board.Bottom)));
            var area = session.Scene.MapArea;
            Assert.True(right.X >= area.Left + Camera.MinVisible && left.X <= area.Right - Camera.MinVisible, $"off the map at view {session.Heading}");
        }
    }

    [Fact]
    public void Us13_sc5_zoom_about_the_mouse_keeps_its_point_on_a_turned_board()
    {
        session.Rotate(1);
        var board = session.Scene.BoardBounds!.Value;
        var mouse = session.Camera.ToScreen(new Point2((board.Left + board.Right) / 2, (board.Top + board.Bottom) / 2));
        var under = session.Camera.ToWorld(mouse);

        session.Wheel(2, mouse);

        var now = session.Camera.ToWorld(mouse);
        Assert.InRange(now.X - under.X, -1, 1);
        Assert.InRange(now.Y - under.Y, -1, 1);
    }

    [Fact]
    public void The_view_does_not_turn_under_the_desk()
    {
        session.DeskOpen = true;

        session.Rotate(1);

        Assert.Equal(0, session.Heading);
    }
}
