using System.Diagnostics;
using MarsTown.Docs.Cli;
using MarsTown.Docs.Tests.Harness;

namespace MarsTown.Docs.Tests;

/// <summary>The docs-mirror command line (contracts/cli.md; FR-011, FR-014, SC-004).</summary>
public sealed class CliTests
{
    private static (int Exit, string Out, string Err) Run(params string[] args)
    {
        var stdout = new StringWriter { NewLine = "\n" };
        var stderr = new StringWriter { NewLine = "\n" };
        var exit = CommandLine.Run(args, stdout, stderr);
        return (exit, stdout.ToString(), stderr.ToString());
    }

    private static FixtureFolder Wiki() => new(new Dictionary<string, string> { ["wiki/index.md"] = "# Wiki\n" });

    [Fact]
    public void Generate_on_a_given_docs_folder_writes_the_mirror_lists_the_pages_and_exits_0()
    {
        using var folder = Wiki();

        var (exit, output, error) = Run("generate", "--docs", folder.Root);

        Assert.Equal((0, "wrote html/wiki/index.html\n", string.Empty), (exit, output, error));
        Assert.True(folder.Exists("html/wiki/index.html"));
    }

    [Fact]
    public void Check_on_a_current_mirror_prints_nothing_and_exits_0()
    {
        using var folder = Wiki();
        Run("generate", "--docs", folder.Root);

        Assert.Equal((0, string.Empty, string.Empty), Run("check", "--docs", folder.Root));
    }

    [Fact]
    public void Check_failure_names_the_page_and_the_command_to_run_and_exits_1()
    {
        using var folder = Wiki();

        var (exit, output, _) = Run("check", "--docs", folder.Root);

        Assert.Equal(1, exit);
        Assert.Equal("FAIL wiki/index.md: no HTML page (run: docs-mirror generate)\n", output);
    }

    [Fact]
    public void A_broken_link_is_a_warning_and_generate_still_exits_0()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string> { ["wiki/index.md"] = "[x](gone.md)" });

        var (exit, output, _) = Run("generate", "--docs", folder.Root);

        Assert.Equal(0, exit);
        Assert.Equal("wrote html/wiki/index.html\nWARN wiki/index.md: link to a missing page: gone.md\n", output);
    }

    [Theory]
    [InlineData(new string[0], "usage: docs-mirror generate|check [--docs <folder>]")]
    [InlineData(new[] { "publish" }, "docs-mirror: unknown command 'publish'; usage: docs-mirror generate|check [--docs <folder>]")]
    [InlineData(new[] { "check", "--fast" }, "docs-mirror: unknown option '--fast'; usage: docs-mirror generate|check [--docs <folder>]")]
    [InlineData(new[] { "check", "--docs" }, "docs-mirror: --docs needs a folder; usage: docs-mirror generate|check [--docs <folder>]")]
    public void Usage_errors_print_one_line_on_standard_error_and_exit_2(string[] args, string message)
    {
        Assert.Equal((2, string.Empty, message + "\n"), Run(args));
    }

    [Fact]
    public void Duplicate_docs_option_prints_one_line_on_standard_error_and_exits_2()
    {
        using var folder = Wiki();

        var (exit, output, error) = Run("check", "--docs", "", "--docs", folder.Root);

        Assert.Equal((2, string.Empty, "docs-mirror: --docs is given twice; usage: docs-mirror generate|check [--docs <folder>]\n"), (exit, output, error));
    }

    [Fact]
    public void A_missing_docs_folder_prints_one_line_on_standard_error_and_exits_2()
    {
        var missing = Path.Combine(Path.GetTempPath(), "marstown-tests", "no-such-" + Guid.NewGuid().ToString("N"));

        var (exit, output, error) = Run("check", "--docs", missing);

        Assert.Equal((2, string.Empty), (exit, output));
        Assert.Equal($"docs-mirror: docs folder not found: {missing}\n", error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a\0b")]
    public void An_invalid_docs_folder_prints_one_line_on_standard_error_and_exits_2(string docs)
    {
        var (exit, output, error) = Run("check", "--docs", docs);

        Assert.Equal((2, string.Empty), (exit, output));
        Assert.StartsWith("docs-mirror: ", error);
        Assert.Single(error.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void An_io_error_while_generating_prints_one_line_on_standard_error_and_exits_2()
    {
        using var folder = Wiki();
        folder.Write("html/wiki/index.html", "hand edit");

        using (new FileStream(folder.FullPath("html/wiki/index.html"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var (exit, output, error) = Run("generate", "--docs", folder.Root);

            Assert.Equal((2, string.Empty), (exit, output));
            Assert.StartsWith("docs-mirror: ", error);
            Assert.Single(error.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        }
    }

    [Fact]
    public void Without_docs_the_folder_is_docs_under_the_current_directory()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string> { ["docs/wiki/index.md"] = "# Wiki\n" });

        var result = RunProcess(folder.Root, "check");

        Assert.Equal(1, result.Exit);
        Assert.Equal("FAIL wiki/index.md: no HTML page (run: docs-mirror generate)\n", result.Out);
    }

    [Fact]
    public void The_real_console_program_generates_then_checks_with_the_documented_exit_codes()
    {
        using var folder = Wiki();

        Assert.Equal(1, RunProcess(folder.Root, "check", "--docs", folder.Root).Exit);
        Assert.Equal((0, "wrote html/wiki/index.html\n", string.Empty), RunProcess(folder.Root, "generate", "--docs", folder.Root));
        Assert.Equal((0, string.Empty, string.Empty), RunProcess(folder.Root, "check", "--docs", folder.Root));
        Assert.Equal(2, RunProcess(folder.Root, "bogus").Exit);
    }

    [Fact]
    public void FR011_the_tool_and_library_reference_no_networking_assembly()
    {
        var referenced = typeof(MirrorGenerator).Assembly.GetReferencedAssemblies()
            .Concat(typeof(CommandLine).Assembly.GetReferencedAssemblies())
            .Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(referenced, name => name.StartsWith("System.Net", StringComparison.Ordinal));
    }

    private static (int Exit, string Out, string Err) RunProcess(string workingDirectory, params string[] args)
    {
        var tool = Path.Combine(AppContext.BaseDirectory, "docs-mirror.dll");
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(tool);
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("docs-mirror did not start");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, stdout.Result.Replace("\r\n", "\n"), stderr.Replace("\r\n", "\n"));
    }
}
