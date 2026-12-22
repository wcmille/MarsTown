using MarsTown.Farm.Plots;
using MarsTown.Farm.Tests.Scenarios;

namespace MarsTown.Farm.Tests.Floyd;

/// <summary>The farm asks the file system about each reported file once (D14).</summary>
public sealed class FileExistsCostTests
{
    [Fact]
    public void Each_reported_file_is_checked_once()
    {
        var asked = new List<string>();
        var report = Us1PlotTests.Report([Us1PlotTests.File("src/A.cs", 10, 90), Us1PlotTests.File("src/Old.cs", 10, 90), Us1PlotTests.File("src/B.cs", 20, 50)]);

        var farm = FarmDeriver.Derive(report, FarmState.Fresh, new PlotRect(0, 0, 800, 500), path =>
        {
            asked.Add(path);
            return path != "src/Old.cs";
        });

        Assert.Equal(["src/A.cs", "src/B.cs", "src/Old.cs"], asked.Order(StringComparer.Ordinal));
        Assert.Equal(["src/Old.cs"], farm.GoneFiles);
        Assert.Equal(["src/A.cs", "src/B.cs"], farm.Plots.Select(p => p.Path).Order(StringComparer.Ordinal));
    }
}
