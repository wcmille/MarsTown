using MarsTown.Farm.Runners;

namespace MarsTown.Farm.Tests.Slow;

/// <summary>
/// Starts real processes: <c>py</c> with a stand-in script (never the real CodeMetrics) and <c>dotnet test</c> on a
/// tiny fixture project restored from the local package cache only. Not part of the fast suite.
/// </summary>
[Trait("Category", "Slow")]
public sealed class RealToolTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "marstown-tests", "tools-" + Guid.NewGuid().ToString("N"));

    public RealToolTests() => Directory.CreateDirectory(root);

    private string Script(string body)
    {
        var path = Path.Combine(root, "code_metrics.py");
        File.WriteAllText(path, body);
        return path;
    }

    [Fact]
    public async Task A_script_that_writes_a_report_and_exits_zero_is_a_success()
    {
        var script = Script("""
            import sys, os
            out = sys.argv[sys.argv.index("--out-dir") + 1]
            os.makedirs(out, exist_ok=True)
            open(os.path.join(out, "summary.md"), "w").write("Run 2026-12-16 09:10, commit `abc1234` (x), csharp.\n")
            """);

        var result = await new CodeMetricsRunner(script).RunAsync(root, CancellationToken.None);

        Assert.True(result.Ok, result.Message);
        Assert.True(File.Exists(Path.Combine(root, "dev_tools", "summary.md")));
    }

    [Fact]
    public async Task A_script_that_exits_nonzero_is_a_failure()
    {
        var result = await new CodeMetricsRunner(Script("import sys\nsys.exit(3)\n")).RunAsync(root, CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Contains("3", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_script_that_runs_past_the_timeout_is_a_failure()
    {
        var runner = new CodeMetricsRunner(Script("import time\ntime.sleep(20)\n"), timeout: TimeSpan.FromSeconds(2));

        var result = await runner.RunAsync(root, CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Contains("timed out", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_fast_tests_of_a_fixture_project_give_red_and_green_and_skip_slow_ones()
    {
        var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        File.WriteAllText(Path.Combine(root, "nuget.config"), $"""
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="cache" value="{cache}" />
              </packageSources>
            </configuration>
            """);
        File.WriteAllText(Path.Combine(root, "Fixture.Tests.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <IsTestProject>true</IsTestProject>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.12.0" />
                <PackageReference Include="xunit" Version="2.9.3" />
                <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
              </ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(root, "FixtureTests.cs"), """
            namespace Fixture;
            public class FixtureTests
            {
                [Xunit.Fact] public void Passes() => Xunit.Assert.True(true);
                [Xunit.Fact] public void Fails() => Xunit.Assert.True(false);
                [Xunit.Fact, Xunit.Trait("Category", "Slow")] public void IsSlow() => Xunit.Assert.True(false);
            }
            """);

        var result = await new FastTestRunner().RunAsync(root, CancellationToken.None);

        Assert.True(result.Readable, result.Message);
        Assert.Equal(
            [new TestOutcome("Fixture.FixtureTests.Fails", TestColor.Red), new TestOutcome("Fixture.FixtureTests.Passes", TestColor.Green)],
            result.Tests);
    }

    [Fact]
    public async Task A_folder_with_nothing_to_test_is_unreadable()
    {
        var result = await new FastTestRunner().RunAsync(root, CancellationToken.None);

        Assert.False(result.Readable);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(root, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }
}
