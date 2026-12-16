namespace MarsTown.Farm.Plots;

/// <summary>An RGB color of the draw list.</summary>
public readonly record struct DrawColor(byte R, byte G, byte B)
{
    /// <summary>The luma (Rec. 601) of the color, 0 to 255: what a grayscale image shows.</summary>
    public double Gray => (0.299 * R) + (0.587 * G) + (0.114 * B);
}

/// <summary>One item of the draw list (data-model.md "Draw list"); the renderer of feature 4 draws them in order.</summary>
public abstract record DrawItem;

/// <summary>A filled rectangle with a pattern name (<c>crops</c>, <c>sparse_crops</c>, <c>weeds_cracks</c>, <c>fallow</c>).</summary>
public sealed record DrawRect(PlotRect Rect, DrawColor Fill, string Pattern) : DrawItem;

/// <summary>A line.</summary>
public sealed record DrawLine(double X1, double Y1, double X2, double Y2, DrawColor Color) : DrawItem;

/// <summary>A filled triangle.</summary>
public sealed record DrawTriangle(double X1, double Y1, double X2, double Y2, double X3, double Y3, DrawColor Fill) : DrawItem;

/// <summary>A text label at a point.</summary>
public sealed record DrawLabel(double X, double Y, string Text) : DrawItem;
