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

    /// <summary>
    /// Wheel steps about <paramref name="mouse"/> (screen pixels) when it is over the board, else about the center of the
    /// map area; nothing changes at the scale limits; the pan limit applies after (FR-019, research R14).
    /// </summary>
    public Camera ZoomAt(int steps, Point2 mouse, Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var scale = Zoom(steps).Scale;
        if (scale == Scale)
        {
            return this;
        }

        var area = scene.MapArea;
        var pivot = IsOverBoard(mouse, scene) ? mouse : new Point2((area.Left + area.Right) / 2, (area.Top + area.Bottom) / 2);
        double WorldOf(int screen, int offset, int center) => ((screen - offset - center) / Scale) + center;
        int OffsetFor(int screen, double world, int center) => (int)Math.Round(screen - (((world - center) * scale) + center), MidpointRounding.AwayFromZero);
        var zoomed = new Camera(
            OffsetFor(pivot.X, WorldOf(pivot.X, OffsetX, CenterX), CenterX),
            OffsetFor(pivot.Y, WorldOf(pivot.Y, OffsetY, CenterY), CenterY),
            scale);
        return scene.BoardBounds is Bounds board ? zoomed.Limit(board, area) : zoomed;
    }

    /// <summary>True when <paramref name="mouse"/> is inside the map area and over a ground polygon or an object's body.</summary>
    public bool IsOverBoard(Point2 mouse, Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!scene.MapArea.Contains(mouse))
        {
            return false;
        }

        var world = ToWorld(mouse);
        return scene.Primitives.OfType<PolygonPrimitive>().Any(p => p.Kind is not ("background" or "banner" or "ticker" or "tooltip" or "sheet" or RotateButtons.Kind or Menu.MenuLayout.Kind) && Hover.Contains(p.Points, world));
    }

    /// <summary>The window's map area changed from <paramref name="oldArea"/> to <paramref name="newArea"/>: the world point at its center stays at its center (US11 sc.3).</summary>
    public Camera Resize(Bounds oldArea, Bounds newArea) => this with
    {
        OffsetX = OffsetX + ((newArea.Left + newArea.Right) / 2) - ((oldArea.Left + oldArea.Right) / 2),
        OffsetY = OffsetY + ((newArea.Top + newArea.Bottom) / 2) - ((oldArea.Top + oldArea.Bottom) / 2),
    };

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
