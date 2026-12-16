namespace MarsTown.Game;

/// <summary>An image as rows of RGBA bytes, top row first.</summary>
public sealed record RgbaImage(int Width, int Height, byte[] Rgba);
