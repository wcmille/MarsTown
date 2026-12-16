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

    public Point2 ToScreen(Point2 world) => new(
        (int)Math.Round(((world.X - CenterX) * Scale) + CenterX, MidpointRounding.AwayFromZero) + OffsetX,
        (int)Math.Round(((world.Y - CenterY) * Scale) + CenterY, MidpointRounding.AwayFromZero) + OffsetY);

    public Point2 ToWorld(Point2 screen) => new(
        (int)Math.Round(((screen.X - OffsetX - CenterX) / Scale) + CenterX, MidpointRounding.AwayFromZero),
        (int)Math.Round(((screen.Y - OffsetY - CenterY) / Scale) + CenterY, MidpointRounding.AwayFromZero));
}
