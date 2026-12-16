using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Sprites;

/// <summary>Spec 012 User Story 5 (T023): a sprite folder maps <c>key.png</c> files with a PNG signature; it never throws.</summary>
public sealed class FolderSpriteSetTests : IDisposable
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-sprites-" + Guid.NewGuid().ToString("N"));

    public FolderSpriteSetTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void A_png_named_after_a_key_gives_a_sprite_for_that_key_only()
    {
        File.WriteAllBytes(Path.Combine(folder, "solidfloor.png"), [.. PngSignature, 0, 0, 0, 0]);

        var set = new FolderSpriteSet(folder);

        Assert.Equal(Path.Combine(folder, "solidfloor.png"), set.TryGet(SpriteKey.SolidFloor)?.Path);
        Assert.All(Enum.GetValues<SpriteKey>().Where(k => k != SpriteKey.SolidFloor), k => Assert.Null(set.TryGet(k)));
    }

    [Fact]
    public void A_file_without_the_png_signature_gives_no_sprite()
    {
        File.WriteAllText(Path.Combine(folder, "roof.png"), "not a png");
        File.WriteAllBytes(Path.Combine(folder, "window.png"), [0x89, 0x50]);

        var set = new FolderSpriteSet(folder);

        Assert.Null(set.TryGet(SpriteKey.Roof));
        Assert.Null(set.TryGet(SpriteKey.Window));
    }

    [Fact]
    public void A_missing_folder_is_an_empty_set()
    {
        var set = new FolderSpriteSet(Path.Combine(folder, "missing"));

        Assert.All(Enum.GetValues<SpriteKey>(), k => Assert.Null(set.TryGet(k)));
    }

    [Fact]
    public void The_empty_set_has_no_sprites()
    {
        Assert.All(Enum.GetValues<SpriteKey>(), k => Assert.Null(EmptySpriteSet.Instance.TryGet(k)));
    }
}
