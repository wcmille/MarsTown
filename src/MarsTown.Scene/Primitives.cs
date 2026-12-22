using System.Runtime.CompilerServices;

namespace MarsTown.Scene;

/// <summary>A color with alpha, 0 to 255 per channel.</summary>
public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255);

/// <summary>How a polygon is drawn: filled, edges only, or edges with diagonal hatching.</summary>
public enum Fill
{
    Solid,
    Outline,
    Hatch,
}

/// <summary>One draw primitive, tagged with the map object it belongs to, its kind and the part of the drawing it is.</summary>
public abstract record Primitive(string ObjectId, string Kind, string Part);

/// <summary>A convex polygon in screen pixels.</summary>
public sealed record PolygonPrimitive(
    string ObjectId,
    string Kind,
    string Part,
    EquatableArray<Point2> Points,
    Fill Fill,
    Rgba Color,
    Rgba OutlineColor,
    bool Dashed) : Primitive(ObjectId, Kind, Part);

/// <summary>A one-pixel line; faint lines are drawn lighter.</summary>
public sealed record LinePrimitive(
    string ObjectId,
    string Kind,
    string Part,
    Point2 From,
    Point2 To,
    Rgba Color,
    bool Dashed,
    bool Faint) : Primitive(ObjectId, Kind, Part);

/// <summary>Text in the built-in bitmap font, top-left corner at <see cref="Position"/>.</summary>
public sealed record TextPrimitive(
    string ObjectId,
    string Kind,
    string Part,
    string Text,
    Point2 Position,
    int Scale,
    Rgba Color) : Primitive(ObjectId, Kind, Part);

/// <summary>A sprite image drawn into a box in place of a part's shapes (012 US5); the game decodes <see cref="Path"/>.</summary>
public sealed record SpritePrimitive(
    string ObjectId,
    string Kind,
    string Part,
    Sprites.SpriteKey Key,
    Point2 TopLeft,
    int Width,
    int Height,
    string Path) : Primitive(ObjectId, Kind, Part);

/// <summary>What is drawn for one colony state: primitives in painter's order, back to front.</summary>
public sealed record Scene(int Width, int Height, EquatableArray<Primitive> Primitives, string? Banner)
{
    /// <summary>
    /// What is drawn only while the mouse is over an object (FR-020, FR-028): every object's name label and a full
    /// progress bar, tagged with the object's id. <see cref="Primitives"/> never holds them.
    /// </summary>
    public EquatableArray<Primitive> Labels { get; init; } = [];

    /// <summary>
    /// What is worked out once per scene instance and read every frame. Kept beside the scene, not in it, so neither
    /// value equality nor a <c>with</c> copy ever sees it.
    /// </summary>
    private static readonly ConditionalWeakTable<Scene, Derived> Cache = [];

    /// <summary>
    /// The scene as drawn with the mouse over <paramref name="objectId"/>: that object's hover parts drawn last, above
    /// everything. Asking again for the same object gives the same instance.
    /// </summary>
    public Scene WithHover(string? objectId)
    {
        if (objectId is null)
        {
            return this;
        }

        var derived = Cache.GetValue(this, static _ => new Derived());
        if (derived.Hover is { } last && last.ObjectId == objectId)
        {
            return last.Scene;
        }

        var hovered = this with { Primitives = [.. Primitives, .. Labels.Where(p => p.ObjectId == objectId)] };
        derived.Hover = new HoverResult(objectId, hovered);
        return hovered;
    }

    /// <summary>The bounding box of the ground (the board), in map pixels; null for a scene with no ground (FR-018). Worked out once.</summary>
    public Bounds? BoardBounds
    {
        get
        {
            var derived = Cache.GetValue(this, static _ => new Derived());
            derived.Board ??= new StrongBox<Bounds?>(Board(Primitives));
            return derived.Board.Value;
        }
    }

    private static Bounds? Board(EquatableArray<Primitive> primitives)
    {
        var points = primitives.OfType<PolygonPrimitive>().Where(p => p.Kind == "ground").SelectMany(p => p.Points).ToList();
        return points.Count == 0 ? null : new Bounds(points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X), points.Max(p => p.Y));
    }

    private sealed record HoverResult(string ObjectId, Scene Scene);

    private sealed class Derived
    {
        public HoverResult? Hover { get; set; }

        public StrongBox<Bounds?>? Board { get; set; }
    }

    /// <summary>The part of the window the map is seen in: the scene above the ticker strip.</summary>
    public Bounds MapArea => new SceneSize(Width, Height).MapArea;
}

/// <summary>The size of a scene in pixels: the window's back buffer, or the image of a headless render (004 US11).</summary>
public readonly record struct SceneSize(int Width, int Height)
{
    /// <summary>The default and golden-image size, 1280 by 720 (FR-027).</summary>
    public static SceneSize Default => new(SceneBuilder.Width, SceneBuilder.Height);

    /// <summary>The part of the window the map is seen in: above the ticker strip.</summary>
    public Bounds MapArea => new(0, 0, Width, Height - SceneBuilder.TickerStripHeight);

    /// <summary>A box <paramref name="width"/> by <paramref name="height"/> centered in the window, its halves rounded toward zero.</summary>
    public Bounds Centered(int width, int height)
    {
        var left = (Width - width) / 2;
        var top = (Height - height) / 2;
        return new Bounds(left, top, left + width, top + height);
    }
}

/// <summary>A rectangle in whole pixels; <see cref="Right"/> and <see cref="Bottom"/> are the far edges.</summary>
public readonly record struct Bounds(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public bool Contains(Point2 p) => p.X >= Left && p.X < Right && p.Y >= Top && p.Y < Bottom;
}
