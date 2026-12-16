namespace MarsTown.Scene.Sprites;

/// <summary>The parts of a building a sprite can replace (012 research R8).</summary>
public enum SpriteKey
{
    Blueprint,
    Hologram,
    SolidFloor,
    OutlineFloor,
    Roof,
    Cutaway,
    RoofFlag,
    Window,
    Stakes,
}

/// <summary>A sprite image file; decoding and drawing it belong to the game.</summary>
public sealed record SpriteRef(string Path);

/// <summary>Optional images that replace shapes; a key without a sprite keeps its shapes.</summary>
public interface ISpriteSet
{
    SpriteRef? TryGet(SpriteKey key);
}

/// <summary>No sprites: every part is drawn as shapes.</summary>
public sealed class EmptySpriteSet : ISpriteSet
{
    public static EmptySpriteSet Instance { get; } = new();

    private EmptySpriteSet()
    {
    }

    public SpriteRef? TryGet(SpriteKey key) => null;
}

/// <summary>
/// Sprites from a folder the developer names: <c>key.png</c> in lower case, used when the file starts with the PNG
/// signature. It does not decode the image; a missing folder or an unreadable file gives no sprite, never an exception.
/// </summary>
public sealed class FolderSpriteSet(string folder) : ISpriteSet
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public string Folder { get; } = folder;

    public SpriteRef? TryGet(SpriteKey key)
    {
        var path = Path.Combine(Folder, key.ToString().ToLowerInvariant() + ".png");
        return IsPng(path) ? new SpriteRef(path) : null;
    }

    private static bool IsPng(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return false;
            }

            using var stream = File.OpenRead(path);
            var head = new byte[PngSignature.Length];
            return stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) == head.Length && head.AsSpan().SequenceEqual(PngSignature);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}
