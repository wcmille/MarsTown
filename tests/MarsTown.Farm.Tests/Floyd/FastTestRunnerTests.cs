using MarsTown.Farm.Runners;

namespace MarsTown.Farm.Tests.Floyd;

public sealed class FastTestRunnerTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "floyd-trx-" + Guid.NewGuid().ToString("N"));

    public FastTestRunnerTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static string Trx(string testName, string outcome) =>
        $$"""
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testName="{{testName}}" outcome="{{outcome}}" />
          </Results>
        </TestRun>
        """;

    [Fact]
    public void Arguments_do_not_pin_a_single_trx_filename()
    {
        var args = FastTestRunner.Arguments(@"C:\Temp\r");

        Assert.Equal(["test", "--filter", "Category!=Slow", "--logger", "trx", "--results-directory", @"C:\Temp\r"], args);
    }

    [Fact]
    public async Task ReadResultsAsync_combines_multiple_trx_files_sorted_by_name()
    {
        await File.WriteAllTextAsync(Path.Combine(folder, "a.trx"), Trx("Z_Test", "Failed"));
        await File.WriteAllTextAsync(Path.Combine(folder, "b.trx"), Trx("A_Test", "Passed"));

        var result = await FastTestRunner.ReadResultsAsync(folder, 1, CancellationToken.None);

        Assert.True(result.Readable);
        Assert.Equal([new TestOutcome("A_Test", TestColor.Green), new TestOutcome("Z_Test", TestColor.Red)], result.Tests);
    }

    [Fact]
    public async Task ReadResultsAsync_returns_unreadable_when_no_trx_files_exist()
    {
        var result = await FastTestRunner.ReadResultsAsync(folder, 2, CancellationToken.None);

        Assert.False(result.Readable);
        Assert.Contains("exit code 2", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadResultsAsync_returns_unreadable_when_any_trx_file_is_invalid()
    {
        await File.WriteAllTextAsync(Path.Combine(folder, "a.trx"), Trx("A_Test", "Passed"));
        await File.WriteAllTextAsync(Path.Combine(folder, "b.trx"), "<not-trx/>");

        var result = await FastTestRunner.ReadResultsAsync(folder, 0, CancellationToken.None);

        Assert.False(result.Readable);
    }
}
