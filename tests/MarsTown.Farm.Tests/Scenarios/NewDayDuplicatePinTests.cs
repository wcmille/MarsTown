using MarsTown.Farm.Days;
using MarsTown.Farm.Sols;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

/// <summary>
/// Pins which report folder a new day reads and how a throwing CodeMetrics or test runner is turned into a result, so
/// the two folder checks and the two guarded runs can each share one piece of code.
/// </summary>
public sealed class NewDayDuplicatePinTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "newday-pin-" + Guid.NewGuid().ToString("N"));

    public NewDayDuplicatePinTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private void Summary(string folder)
    {
        Directory.CreateDirectory(Path.Combine(root, folder));
        File.WriteAllText(Path.Combine(root, folder, "summary.md"), "# Summary\n");
    }

    [Theory]
    [InlineData(new[] { "dev_tools/summary.md", "metrics/summary.md" }, "dev_tools")]
    [InlineData(new[] { "metrics/summary.md" }, "metrics")]
    [InlineData(new[] { "dev_tools/", "metrics/summary.md" }, "metrics")]
    [InlineData(new[] { "dev_tools/", "metrics/" }, "dev_tools")]
    [InlineData(new[] { "metrics/" }, "dev_tools")]
    [InlineData(new[] { "metrics/notes.md" }, "dev_tools")]
    [InlineData(new string[0], "dev_tools")]
    public void A_folder_counts_only_with_a_summary_and_dev_tools_is_the_answer_when_none_has_one(string[] entries, string expected)
    {
        foreach (var entry in entries)
        {
            if (entry.EndsWith("summary.md", StringComparison.Ordinal))
            {
                Summary(entry[..entry.IndexOf('/', StringComparison.Ordinal)]);
            }
            else if (entry.EndsWith('/'))
            {
                Directory.CreateDirectory(Path.Combine(root, entry.TrimEnd('/')));
            }
            else
            {
                Directory.CreateDirectory(Path.Combine(root, Path.GetDirectoryName(entry)!));
                File.WriteAllText(Path.Combine(root, entry), "x");
            }
        }

        Assert.Equal(Path.Combine(root, expected), NewDay.ReportFolder(root));
    }

    [Fact]
    public async Task A_CodeMetrics_runner_that_is_cancelled_fails_the_day_with_its_message()
    {
        using var rig = new NewDayRig();
        rig.WithReport();
        rig.CodeMetrics.Throws = new OperationCanceledException("stopped by hand");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.FailedCodeMetrics, outcome.Result);
        Assert.Equal(["The CodeMetrics run failed; the day did not advance: stopped by hand"], outcome.Messages);
        Assert.Equal(0, rig.Tests.Calls);
    }

    [Fact]
    public async Task A_test_runner_that_throws_gives_an_unreadable_run_and_the_day_still_advances()
    {
        using var rig = new NewDayRig();
        rig.WithReport();
        rig.Tests.Throws = new OperationCanceledException("dotnet went away");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        Assert.Equal(["Sol 1 begins.", "The test run failed; results are unreadable: dotnet went away"], outcome.Messages);
        Assert.Equal(1, SolCounter.Current(rig.Root));
    }
}
