using System.Xml.Linq;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.App.Tests;

/// <summary>
/// The app library is the game without MonoGame: the shell (MarsTown.Game) holds the window, the renderers, the audio
/// and the SDL events. Checked on the project file, the built assembly and the source, so an edge cannot come back.
/// </summary>
public sealed class AssemblyReferenceTests
{
    private static readonly string Folder = RepoFiles.PathOf(Path.Combine("src", "MarsTown.App"));

    [Theory]
    [InlineData("MonoGame.Framework.DesktopGL")]
    [InlineData("MonoGame.Framework")]
    [InlineData("MonoGame.Library.SDL")]
    [InlineData("MonoGame.Library.OpenAL")]
    [InlineData("MarsTown.Game")]
    [InlineData("marstown-game")]
    [InlineData("MarsTown.Cli")]
    [InlineData("marstown")]
    public void The_app_library_does_not_reference(string name)
    {
        var csproj = XDocument.Load(Path.Combine(Folder, "MarsTown.App.csproj"));
        var references = csproj.Descendants("ProjectReference").Concat(csproj.Descendants("PackageReference"))
            .Select(r => Path.GetFileNameWithoutExtension((string?)r.Attribute("Include") ?? string.Empty))
            .Concat(csproj.Descendants("PackageReference").Select(r => (string?)r.Attribute("Include") ?? string.Empty))
            .ToList();
        var assemblyReferences = typeof(Game.WindowSize).Assembly.GetReferencedAssemblies().Select(r => r.Name).ToList();

        Assert.Contains("MarsTown.Scene", references);
        Assert.DoesNotContain(name, references);
        Assert.DoesNotContain(name, assemblyReferences);
    }

    [Theory]
    [InlineData("Microsoft.Xna")]
    [InlineData("MonoGame")]
    [InlineData("Sdl")]
    public void The_app_library_source_does_not_use(string text)
    {
        var uses = Directory.EnumerateFiles(Folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && File.ReadAllText(f).Contains(text, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.NotEmpty(Directory.EnumerateFiles(Folder, "*.cs", SearchOption.AllDirectories));
        Assert.Empty(uses);
    }

    [Fact]
    public void The_app_library_is_a_library()
    {
        var csproj = XDocument.Load(Path.Combine(Folder, "MarsTown.App.csproj"));

        Assert.Empty(csproj.Descendants("OutputType"));
        Assert.Equal("MarsTown.App", typeof(Game.WindowSize).Assembly.GetName().Name);
    }
}
