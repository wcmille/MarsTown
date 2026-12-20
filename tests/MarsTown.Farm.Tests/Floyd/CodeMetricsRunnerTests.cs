using MarsTown.Farm.Runners;

namespace MarsTown.Farm.Tests.Floyd;

public sealed class CodeMetricsRunnerTests
{
    [Fact]
    public void ScriptFor_trims_trailing_separator_so_CodeMetrics_is_a_sibling()
    {
        var parent = Path.Combine(Path.GetTempPath(), "marstown-tests", "not-a-repo");
        var repo = Path.Combine(parent, "MarsTown") + Path.DirectorySeparatorChar;

        var script = new CodeMetricsRunner().ScriptFor(repo);

        Assert.Equal(Path.Combine(parent, "CodeMetrics", "code_metrics.py"), script);
    }
}
