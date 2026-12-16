namespace MarsTown.Scene;

/// <summary>An arrow key's direction.</summary>
public enum Direction
{
    Left,
    Right,
    Up,
    Down,
}

/// <summary>The view offset and zoom about the screen center; immutable (research R7).</summary>
public sealed record Camera(int OffsetX, int OffsetY, double Scale)
{
    public const int PanStep = 32;
    public const double ZoomStep = 0.1;
    public const double MinScale = 0.5;
    public const double MaxScale = 2.0;

    /// <summary>Pixels of the board that always stay inside the map area on each axis (FR-018, D4).</summary>
    public const int MinVisible = 96;

    private const int CenterX = SceneBuilder.Width / 2;
    private const int CenterY = SceneBuilder.Height / 2;

    public static Camera Default { get; } = new(0, 0, 1);

    /// <summary>An arrow key moves the view one step; the map moves the other way.</summary>
    public Camera Pan(Direction direction) => direction switch
    {
        Direction.Left => this with { OffsetX = OffsetX + PanStep },
        Direction.Right => this with { OffsetX = OffsetX - PanStep },
        Direction.Up => this with { OffsetY = OffsetY + PanStep },
        Direction.Down => this with { OffsetY = OffsetY - PanStep },
        _ => this,
    };

    /// <summary>Wheel steps change the scale by a tenth each, clamped to 0.5 to 2.</summary>
    public Camera Zoom(int steps) =>
        this with { Scale = Math.Clamp(Math.Round(Scale + (ZoomStep * steps), 1), MinScale, MaxScale) };

    /// <summary>A middle-button drag from <paramref name="start"/> to <paramref name="current"/>: the map follows the mouse (FR-017).</summary>
    public Camera Drag(Point2 start, Point2 current) =>
        this with { OffsetX = OffsetX + current.X - start.X, OffsetY = OffsetY + current.Y - start.Y };

    /// <summary>The view moved the least so that <see cref="MinVisible"/> px of <paramref name="board"/> stay inside <paramref name="area"/> on each axis (FR-018).</summary>
    public Camera Limit(Bounds board, Bounds area)
    {
        var topLeft = ToScreen(new Point2(board.Left, board.Top));
        var bottomRight = ToScreen(new Point2(board.Right, board.Bottom));
        return this with
        {
            OffsetX = OffsetX + Shift(topLeft.X, bottomRight.X, area.Left, area.Right),
            OffsetY = OffsetY + Shift(topLeft.Y, bottomRight.Y, area.Top, area.Bottom),
        };
    }

    /// <summary>The least move that keeps <see cref="MinVisible"/> px (or the whole board, if smaller) of [low, high] inside [areaLow, areaHigh].</summary>
    private static int Shift(int low, int high, int areaLow, int areaHigh)
    {
        var need = Math.Min(MinVisible, Math.Min(high - low, areaHigh - areaLow));
        return high < areaLow + need ? areaLow + need - high
            : low > areaHigh - need ? areaHigh - need - low
            : 0;
    }

    public Point2 ToScreen(Point2 world) => new(
        (int)Math.Round(((world.X - CenterX) * Scale) + CenterX, MidpointRounding.AwayFromZero) + OffsetX,
        (int)Math.Round(((world.Y - CenterY) * Scale) + CenterY, MidpointRounding.AwayFromZero) + OffsetY);

    public Point2 ToWorld(Point2 screen) => new(
        (int)Math.Round(((screen.X - OffsetX - CenterX) / Scale) + CenterX, MidpointRounding.AwayFromZero),
        (int)Math.Round(((screen.Y - OffsetY - CenterY) / Scale) + CenterY, MidpointRounding.AwayFromZero));
}
