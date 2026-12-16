using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>Tasks T058 and T073: --hover and --size on the render command (contracts/game-command.md, US9, US11 sc.5).</summary>
public class RenderOptionsTests
{
    private static readonly string Colony = Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json");

    private static (int Exit, byte[]? Png, string Error) Render(params string[] options)
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        var error = new StringWriter();
        try
        {
            var exit = Program.Run(["--render", Colony, .. options, output], error);
            return (exit, File.Exists(output) ? File.ReadAllBytes(output) : null, error.ToString());
        }
        finally
        {
            File.Delete(output);
        }
    }

    [Fact]
    public void Us9_hover_draws_only_that_objects_label()
    {
        var plain = PngTestReader.Decode(Render().Png!);
        var hovered = Render("--hover", "data-core");
        var image = PngTestReader.Decode(hovered.Png!);
        var box = SceneBuilder.Build(ColonyReader.Read(File.ReadAllText(Colony))).Labels.OfType<PolygonPrimitive>().Single(p => p.ObjectId == "data-core" && p.Part == "label_box");
        var (left, top, right, bottom) = (box.Points.Min(p => p.X) - 1, box.Points.Min(p => p.Y) - 1, box.Points.Max(p => p.X) + 1, box.Points.Max(p => p.Y) + 1);

        Assert.Equal(0, hovered.Exit);
        var changed = 0;
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                if (image.Pixel(x, y) != plain.Pixel(x, y))
                {
                    changed++;
                    Assert.True(x >= left && x <= right && y >= top && y <= bottom, $"pixel ({x}, {y}) changed outside the label");
                }
            }
        }

        Assert.True(changed > 0, "the label was not drawn");
    }

    [Fact]
    public void An_unknown_hover_id_gives_the_scene_with_no_label_and_exit_0()
    {
        var unknown = Render("--hover", "building:nope");

        Assert.Equal(0, unknown.Exit);
        Assert.Equal(Render().Png, unknown.Png);
    }

    [Fact]
    public void The_same_hover_render_is_byte_identical()
    {
        Assert.Equal(Render("--hover", "house:hodor").Png, Render("--hover", "house:hodor").Png);
    }

    [Theory]
    [InlineData("--hover")]
    [InlineData("--bogus", "x")]
    [InlineData("--hover", "a", "--hover", "b")]
    public void A_bad_flag_gives_exit_2_and_no_image(params string[] options)
    {
        var bad = Render(options);

        Assert.Equal(2, bad.Exit);
        Assert.Null(bad.Png);
        Assert.Single(bad.Error.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    [Theory]
    [InlineData(800, 600)]
    [InlineData(1920, 1080)]
    [InlineData(1080, 1920)]
    public void Us11_sc5_size_gives_a_png_of_that_size(int width, int height)
    {
        var image = PngTestReader.Decode(Render("--size", $"{width}x{height}").Png!);

        Assert.Equal((width, height), (image.Width, image.Height));
    }

    [Fact]
    public void Us11_sc5_without_size_the_render_is_1280_by_720_and_the_same_as_the_default_size()
    {
        var plain = Render().Png!;
        var image = PngTestReader.Decode(plain);

        Assert.Equal((1280, 720), (image.Width, image.Height));
        Assert.Equal(plain, Render("--size", "1280x720").Png);
        Assert.Equal(Render("--size", "800x600").Png, Render("--size", "800x600").Png);
    }

    [Theory]
    [InlineData("0x0")]
    [InlineData("abc")]
    [InlineData("9000x100")]
    [InlineData("319x600")]
    [InlineData("800x")]
    public void A_bad_size_gives_exit_2_and_one_line(string size)
    {
        var bad = Render("--size", size);

        Assert.Equal(2, bad.Exit);
        Assert.Null(bad.Png);
        Assert.Single(bad.Error.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }
}
