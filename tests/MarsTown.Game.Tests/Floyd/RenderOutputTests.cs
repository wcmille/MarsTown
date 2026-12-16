namespace MarsTown.Game.Tests.Floyd;

public sealed class RenderOutputTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "floyd-render-" + Guid.NewGuid().ToString("N"));

    public RenderOutputTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void An_output_file_that_cannot_be_written_gives_one_line_on_standard_error_and_exit_code_2()
    {
        var colony = Path.Combine(folder, "colony.json");
        File.WriteAllText(colony, "{}");
        var error = new StringWriter();

        var code = Program.Run(["--render", colony, Path.Combine(folder, "missing-folder", "out.png")], error);

        Assert.Equal(2, code);
        Assert.Single(error.ToString().TrimEnd().Split('\n'));
    }
}
