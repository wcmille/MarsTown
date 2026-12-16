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
public sealed record Scene(int Width, int Height, EquatableArray<Primitive> Primitives, string? Banner);
