using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>004 US14, FR-033, FR-034: the mouse is read from events, so nothing between two updates is lost.</summary>
public class InputQueueTests
{
    private static readonly Point2 Start = new(600, 300);

    private readonly InputQueue queue = new();
    private readonly List<Point2> clicks = [];
    private readonly MapSession session = new(() => new ColonySnapshot("{}", "[]"));
    private readonly PointerInput input;

    public InputQueueTests()
    {
        session.Update(TimeSpan.Zero, focused: true);
        input = new PointerInput(queue);
    }

    private void Feed(PointerKind kind, MouseButton button, Point2 at) => queue.Add(new PointerEvent(kind, button, at));

    private void Update(bool active = true) => input.Apply(session, clicks.Add, active);

    [Fact]
    public void Us14_sc1_a_press_and_an_immediate_move_in_one_update_pan_from_the_press_point()
    {
        Feed(PointerKind.Down, MouseButton.Middle, Start);
        Feed(PointerKind.Move, MouseButton.Middle, new Point2(650, 320));
        Update();

        Assert.Equal((50, 20), (session.Camera.OffsetX, session.Camera.OffsetY));
        Assert.True(session.IsDragging);
    }

    [Fact]
    public void A_drag_goes_on_over_later_updates_and_ends_where_the_button_is_released()
    {
        Feed(PointerKind.Down, MouseButton.Middle, Start);
        Update();
        Feed(PointerKind.Move, MouseButton.Middle, new Point2(610, 300));
        Update();
        Feed(PointerKind.Up, MouseButton.Middle, new Point2(630, 290));
        Feed(PointerKind.Move, MouseButton.Middle, new Point2(700, 400));
        Update();

        Assert.Equal((30, -10), (session.Camera.OffsetX, session.Camera.OffsetY));
        Assert.False(session.IsDragging);
    }

    [Fact]
    public void A_press_and_release_between_two_updates_is_one_click_at_its_position()
    {
        Feed(PointerKind.Down, MouseButton.Left, Start);
        Feed(PointerKind.Up, MouseButton.Left, new Point2(602, 301));
        Update();
        Update();

        Assert.Equal([new Point2(602, 301)], clicks);
    }

    [Fact]
    public void A_release_far_from_the_press_or_without_one_is_no_click()
    {
        Feed(PointerKind.Up, MouseButton.Left, Start);
        Feed(PointerKind.Down, MouseButton.Left, Start);
        Feed(PointerKind.Up, MouseButton.Left, new Point2(650, 300));
        Update();

        Assert.Empty(clicks);
    }

    [Fact]
    public void Without_focus_the_drag_ends_and_the_events_are_dropped()
    {
        Feed(PointerKind.Down, MouseButton.Middle, Start);
        Update();
        Feed(PointerKind.Down, MouseButton.Left, Start);
        Feed(PointerKind.Up, MouseButton.Left, Start);
        Update(active: false);
        Update();

        Assert.False(session.IsDragging);
        Assert.Empty(clicks);
    }
}
