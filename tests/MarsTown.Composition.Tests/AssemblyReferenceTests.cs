using System.Xml.Linq;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Composition.Tests;

/// <summary>
/// The composition builds objects only: it draws nothing and knows neither caller. Checked on the project file, the built
/// assembly and the source, so an edge cannot come back.
/// </summary>
public sealed class AssemblyReferenceTests
{
    [Theory]
    [InlineData("MarsTown.Scene")]
    [InlineData("MarsTown.Farm")]
    [InlineData("MarsTown.Game")]
    [InlineData("MarsTown.App")]
    [InlineData("MarsTown.Cli")]
    [InlineData("MonoGame.Framework")]
    public void The_composition_does_not_reference(string project)
    {
        var csproj = XDocument.Load(RepoFiles.PathOf(Path.Combine("src", "MarsTown.Composition", "MarsTown.Composition.csproj")));
        var references = csproj.Descendants("ProjectReference").Concat(csproj.Descendants("PackageReference"))
            .Select(r => Path.GetFileNameWithoutExtension((string?)r.Attribute("Include") ?? string.Empty))
            .ToList();
        var assemblyReferences = typeof(ComposedFolder).Assembly.GetReferencedAssemblies().Select(r => r.Name).ToList();
        var sourceUses = Directory.EnumerateFiles(RepoFiles.PathOf(Path.Combine("src", "MarsTown.Composition")), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && File.ReadAllText(f).Contains(project.Replace("MonoGame.Framework", "Microsoft.Xna", StringComparison.Ordinal), StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Contains("MarsTown.Desk", references);
        Assert.DoesNotContain(project, references);
        Assert.DoesNotContain(project, assemblyReferences);
        Assert.Empty(sourceUses);
    }
}
