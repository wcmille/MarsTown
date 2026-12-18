using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>What a mouse event says happened.</summary>
public enum PointerKind
{
    Move,
    Down,
    Up,
}

/// <summary>One mouse event with the position it happened at; <see cref="Button"/> means nothing for a move.</summary>
public readonly record struct PointerEvent(PointerKind Kind, MouseButton Button, Point2 At);

/// <summary>
/// The mouse events since the last update, in order (004 FR-033, FR-034). Reading the mouse's state once per update
/// loses a press and release between two reads and takes the press point late; events carry their own positions.
/// </summary>
public sealed class InputQueue
{
    private readonly List<PointerEvent> events = [];

    public void Add(PointerEvent pointer) => events.Add(pointer);

    /// <summary>The events added since the last call.</summary>
    public IReadOnlyList<PointerEvent> Take()
    {
        PointerEvent[] taken = [.. events];
        events.Clear();
        return taken;
    }
}

/// <summary>Turns the queued events into the middle drag of a <see cref="MapSession"/> and into left clicks.</summary>
public sealed class PointerInput(InputQueue queue)
{
    private Point2? pressedAt;

    /// <summary>
    /// Plays the events since the last call: the middle button drags the map from its press to its release, and a left
    /// press and release at most <see cref="Beacons.ClickSlop"/> pixels apart is a click. Without focus a drag ends and
    /// the events are dropped.
    /// </summary>
    public void Apply(MapSession session, Action<Point2> click, bool active)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(click);
        var events = queue.Take();
        if (!active)
        {
            pressedAt = null;
            session.FocusLost();
            return;
        }

        foreach (var (kind, button, at) in events)
        {
            if (kind == PointerKind.Move)
            {
                session.DragTo(at);
            }
            else if (button == MouseButton.Middle)
            {
                Middle(session, kind, at);
            }
            else if (button == MouseButton.Left)
            {
                Left(click, kind, at);
            }
        }
    }

    private static void Middle(MapSession session, PointerKind kind, Point2 at)
    {
        if (kind == PointerKind.Down)
        {
            session.BeginDrag(MouseButton.Middle, at);
            return;
        }

        session.DragTo(at);
        session.EndDrag();
    }

    private void Left(Action<Point2> click, PointerKind kind, Point2 at)
    {
        if (kind == PointerKind.Down)
        {
            pressedAt = at;
            return;
        }

        if (pressedAt is { } from && Beacons.IsClick(from, at))
        {
            click(at);
        }

        pressedAt = null;
    }
}
