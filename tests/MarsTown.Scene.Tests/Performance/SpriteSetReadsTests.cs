using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Performance;

/// <summary>S13: a sprite folder reads each file once, not on every scene build.</summary>
public sealed class SpriteSetReadsTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-sprite-reads-" + Guid.NewGuid().ToString("N"));

    public SpriteSetReadsTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void A_sprite_set_does_not_read_the_folder_again_on_a_second_build()
    {
        var file = Path.Combine(folder, "roof.png");
        File.WriteAllBytes(file, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]);
        var set = new FolderSpriteSet(folder);
        var view = new ColonyView(1, [new FeatureView("001-f", 1, "f", "Planned", true, "solid", 1, 1, false, 0.5)], [], [], [], null);
        var first = SceneBuilder.Build(view, [], null, set);

        // A file read again would now be missing (and a new one found); a set read once still gives the same sprites.
        File.Delete(file);
        File.WriteAllBytes(Path.Combine(folder, "window.png"), [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]);
        var second = SceneBuilder.Build(view, [], null, set);

        Assert.Equal(SceneText.Serialize(first), SceneText.Serialize(second));
    }
}
