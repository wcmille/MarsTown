using MarsTown.Scene;
using MarsTown.Scene.Sprites;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 012 Phase 7 (T030, T031, SC-006): the six stages of stages.png, the height cases and the sprite fallback as
/// golden images. Each waits in Golden/candidates/ until the developer approves it.
/// </summary>
public sealed class StagesGoldenTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-sprites-" + Guid.NewGuid().ToString("N"));

    public StagesGoldenTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact(Skip = "awaiting developer approval of the candidate image in Golden/candidates/stages.firstrow.png")]
    public void Stages_match_the_approved_golden() => GoldenTests.AssertGolden("stages");

    [Fact(Skip = "awaiting developer approval of the candidate image in Golden/candidates/height.firstrow.png")]
    public void Height_cases_match_the_approved_golden() => GoldenTests.AssertGolden("height");

    [Fact(Skip = "awaiting developer approval of the candidate image in Golden/candidates/sprites.firstrow.png")]
    public void A_partial_sprite_set_with_shapes_for_the_rest_matches_the_approved_golden() => GoldenTests.CompareWithGolden("sprites", RenderWithSprites());

    [Fact]
    public void The_sprite_render_is_the_same_twice_and_differs_from_the_shapes()
    {
        var first = RenderWithSprites();

        Assert.Equal(first, RenderWithSprites());
        Assert.NotEqual(first, GoldenTests.RenderThroughCommand("stages.json"));
    }

    /// <summary>stages.json with generated sprites for the solid floors and the roof flag only; every other part stays shapes.</summary>
    private byte[] RenderWithSprites()
    {
        WritePng("solidfloor.png", 16, 4, (x, y) => y == 0 ? new Rgba(0x3a, 0x40, 0x4c) : x % 4 == 0 ? new Rgba(0xff, 0xe2, 0x7a) : new Rgba(0x8f, 0x9c, 0xb0));
        WritePng("roofflag.png", 8, 8, (x, y) => x == 0 ? new Rgba(0xe8, 0xee, 0xf6) : y < 4 && x < 6 ? new Rgba(0xff, 0x5a, 0x5a) : new Rgba(0, 0, 0, 0));
        var view = ColonyReader.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "stages.json")));
        return SceneImage.Png(SceneBuilder.Build(view, [], null, new FolderSpriteSet(folder)));
    }

    private void WritePng(string name, int width, int height, Func<int, int, Rgba> pixel)
    {
        var rgba = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var c = pixel(x, y);
                var i = ((y * width) + x) * 4;
                (rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]) = (c.R, c.G, c.B, c.A);
            }
        }

        File.WriteAllBytes(Path.Combine(folder, name), PngWriter.Encode(new RgbaImage(width, height, rgba)));
    }
}
