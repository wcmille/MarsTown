using MarsTown.Scene;
using MarsTown.Scene.Sprites;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 012 User Story 5 (T027): the game draws a sprite's PNG into its box, skips one it cannot decode, and reads a
/// sprite folder given with --sprites. The test PNGs are generated at run time, so no asset file is in the repo (004 FR-013).
/// </summary>
public sealed class SpriteRenderTests : IDisposable
{
    private static readonly Rgba Black = new(0, 0, 0);
    private static readonly Rgba Red = new(220, 30, 40);
    private static readonly Rgba Blue = new(30, 40, 220);

    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-sprites-" + Guid.NewGuid().ToString("N"));

    public SpriteRenderTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void A_sprite_draws_its_image_pixels_into_its_box()
    {
        var png = WritePng("roof.png", 4, 4, Red);
        var scene = Scene32(new SpritePrimitive("b", "building", "roof", SpriteKey.Roof, new Point2(8, 8), 12, 12, png));

        var image = OffscreenRenderer.Render(32, 32, d => PrimitiveRenderer.Draw(d, scene));

        Assert.Equal((Red.R, Red.G, Red.B, (byte)255), image.Pixel(10, 10));
        Assert.Equal((Red.R, Red.G, Red.B, (byte)255), image.Pixel(18, 18));
        Assert.Equal((Black.R, Black.G, Black.B, (byte)255), image.Pixel(4, 4));
        Assert.Equal((Black.R, Black.G, Black.B, (byte)255), image.Pixel(22, 22));
    }

    [Fact]
    public void A_kept_renderer_decodes_each_sprite_file_once_not_every_frame()
    {
        var png = WritePng("roof.png", 4, 4, Red);
        var scene = Scene32(new SpritePrimitive("b", "building", "roof", SpriteKey.Roof, new Point2(8, 8), 12, 12, png));

        var image = OffscreenRenderer.Render(32, 32, d =>
        {
            using var renderer = new PrimitiveRenderer(d);
            renderer.Draw(scene, Camera.Default);
            WritePng("roof.png", 4, 4, Blue);
            d.Clear(Microsoft.Xna.Framework.Color.Black);
            renderer.Draw(scene, Camera.Default);
        });

        Assert.Equal((Red.R, Red.G, Red.B, (byte)255), image.Pixel(10, 10));
    }

    [Fact]
    public void A_sprite_file_that_cannot_be_decoded_draws_nothing_and_does_not_throw()
    {
        var path = Path.Combine(folder, "roof.png");
        File.WriteAllBytes(path, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3]);
        var scene = Scene32(new SpritePrimitive("b", "building", "roof", SpriteKey.Roof, new Point2(8, 8), 12, 12, path));

        var image = OffscreenRenderer.Render(32, 32, d => PrimitiveRenderer.Draw(d, scene));

        Assert.Equal((Black.R, Black.G, Black.B, (byte)255), image.Pixel(10, 10));
    }

    [Fact]
    public void The_render_command_draws_the_sprites_of_the_folder_given_with_sprites()
    {
        WritePng("roof.png", 4, 4, Red);

        var plain = GoldenTests.RenderThroughCommand("progress.json");
        var withSprites = Render(["--sprites", folder]);
        var withoutFile = Render(["--sprites", Path.Combine(folder, "empty")], createFolder: true);

        Assert.NotEqual(plain, withSprites);
        Assert.Equal(plain, withoutFile);
    }

    [Fact]
    public void The_render_command_reports_a_missing_sprite_folder_and_exits_2()
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        var missing = Path.Combine(folder, "missing");
        var error = new StringWriter();

        var exit = Program.Run(["--render", Fixture("progress.json"), "--sprites", missing, output], error);

        Assert.Equal(2, exit);
        Assert.StartsWith($"marstown-game: cannot read sprite folder {missing}", error.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(output));
    }

    private byte[] Render(string[] sprites, bool createFolder = false)
    {
        if (createFolder)
        {
            Directory.CreateDirectory(sprites[1]);
        }

        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        try
        {
            Assert.Equal(0, Program.Run(["--render", Fixture("progress.json"), .. sprites, output], TextWriter.Null));
            return File.ReadAllBytes(output);
        }
        finally
        {
            File.Delete(output);
        }
    }

    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private string WritePng(string name, int width, int height, Rgba color)
    {
        var rgba = new byte[width * height * 4];
        for (var i = 0; i < rgba.Length; i += 4)
        {
            (rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]) = (color.R, color.G, color.B, color.A);
        }

        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, PngWriter.Encode(new RgbaImage(width, height, rgba)));
        return path;
    }

    private static Scene.Scene Scene32(Primitive sprite) => new(
        32,
        32,
        [new PolygonPrimitive("bg", "background", "background", [new(0, 0), new(32, 0), new(32, 32), new(0, 32)], Fill.Solid, Black, Black, false), sprite],
        null);
}
