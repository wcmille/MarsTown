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
/// Each file is looked at once, the first time its key is asked for; later scene builds reuse the answer.
/// </summary>
public sealed class FolderSpriteSet : ISpriteSet
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly Lazy<SpriteRef?>[] sprites;

    public FolderSpriteSet(string folder)
    {
        Folder = folder;
        sprites = [.. Enum.GetValues<SpriteKey>().Select(k => new Lazy<SpriteRef?>(() => Read(k)))];
    }

    public string Folder { get; }

    public SpriteRef? TryGet(SpriteKey key) => (int)key >= 0 && (int)key < sprites.Length ? sprites[(int)key].Value : Read(key);

    private SpriteRef? Read(SpriteKey key)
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

            return File.ReadAllBytes(path).AsSpan().StartsWith(PngSignature);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}
