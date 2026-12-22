using System.Xml.Linq;
using MarsTown.Farm.Plots;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Constraints;

/// <summary>
/// The farm (feature 008) works on farm state only: it does not reference the projects that draw it, which the game joins
/// to it. Checked on the project file, the built assembly and the farm's source, so the edge cannot come back.
/// </summary>
public sealed class AssemblyReferenceTests
{
    [Theory]
    [InlineData("MarsTown.Scene")]
    public void The_farm_does_not_reference(string project)
    {
        var csproj = XDocument.Load(RepoFiles.PathOf(Path.Combine("src", "MarsTown.Farm", "MarsTown.Farm.csproj")));
        var projectReferences = csproj.Descendants("ProjectReference")
            .Select(r => Path.GetFileNameWithoutExtension((string?)r.Attribute("Include") ?? string.Empty))
            .ToList();
        var assemblyReferences = typeof(FarmView).Assembly.GetReferencedAssemblies().Select(r => r.Name).ToList();
        var sourceUses = Directory.EnumerateFiles(RepoFiles.PathOf(Path.Combine("src", "MarsTown.Farm")), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && File.ReadAllText(f).Contains(project + ";", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Contains("MarsTown.Store", projectReferences);
        Assert.DoesNotContain(project, projectReferences);
        Assert.DoesNotContain(project, assemblyReferences);
        Assert.Empty(sourceUses);
    }
}
