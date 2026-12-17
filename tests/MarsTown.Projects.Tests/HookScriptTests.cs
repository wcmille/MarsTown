using System.Text;
using System.Text.Json.Nodes;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>
/// 016 T047 (FR-032, US8 sc.8, D18): the hook script P12 and the hook settings P13, run under Windows PowerShell in a
/// temporary project with a fake <c>marstown.ps1</c> that logs its arguments, folder and standard input. The input
/// fields are the documented ones (agent_type, cwd, hook_event_name); a live Claude Code run is still owed (R15).
/// </summary>
public sealed class HookScriptTests : IDisposable
{
    private const string FakeShim = """
        $log = Join-Path $PSScriptRoot 'shim.log'
        $stdin = (@($input) -join "`n")
        Add-Content -LiteralPath $log -Value ("{0}|{1}|{2}" -f ($args -join ' '), (Get-Location).Path, $stdin) -Encoding UTF8
        if ($env:FAKE_SHIM_FAIL) { Write-Output 'noise on standard output'; exit 2 }
        exit 0
        """;

    private readonly string project = Path.Combine(Path.GetTempPath(), "marstown-tests", "hook-" + Guid.NewGuid().ToString("N"));
    private readonly string work;

    public HookScriptTests()
    {
        work = Path.Combine(project, "sub");
        Directory.CreateDirectory(Path.Combine(project, ".claude", "agents"));
        Directory.CreateDirectory(Path.Combine(project, ".marstown", "tools"));
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(project, ".claude", "agents", "tester.md"), "---\nname: tester\n---\n");
        File.WriteAllBytes(Hook, Templates.Bytes(Templates.Hook));
        File.WriteAllText(Path.Combine(project, ".marstown", "tools", "marstown.ps1"), FakeShim);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(project, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
    }

    private string Hook => Path.Combine(project, ".marstown", "tools", "marstown-hook.ps1");

    private string Log => Path.Combine(project, ".marstown", "tools", "shim.log");

    private string[] Calls => File.Exists(Log) ? File.ReadAllLines(Log).Where(l => l.Length > 0).ToArray() : [];

    private string Input(string agent, string hookEvent = "SubagentStart") =>
        new JsonObject { ["session_id"] = "s1", ["hook_event_name"] = hookEvent, ["agent_id"] = "a1", ["agent_type"] = agent, ["cwd"] = work }.ToJsonString();

    private PowerShell.Result Run(string? stdin, string kind, Dictionary<string, string?>? environment = null) =>
        PowerShell.Run(project, stdin, environment ?? new() { ["CLAUDE_PROJECT_DIR"] = project }, ["-ExecutionPolicy", "Bypass", "-File", Hook, kind]);

    [Fact]
    public void A_start_of_a_project_agent_sends_one_started_report_from_the_agents_folder()
    {
        var result = Run(Input("Tester"), "started");

        Assert.Equal((0, string.Empty), (result.ExitCode, result.Output));
        var call = Assert.Single(Calls).Split('|', 3);
        Assert.Equal("report", call[0]);
        Assert.Equal(work, call[1].TrimEnd('\\'));
        var report = JsonNode.Parse(call[2])!.AsObject();
        Assert.Equal((2, "agent", "tester", "started"), ((int)report["template_version"]!, (string)report["actor"]!, (string)report["agent"]!, (string)report["kind"]!));
    }

    [Fact]
    public void A_stop_sends_done()
    {
        var result = Run(Input("tester", "SubagentStop"), "done");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("done", (string)JsonNode.Parse(Assert.Single(Calls).Split('|', 3)[2])!["kind"]!);
    }

    [Theory]
    [InlineData("general-purpose")]
    [InlineData("..\\..\\tester")]
    [InlineData("tester.md")]
    [InlineData("")]
    public void An_agent_without_a_definition_file_sends_nothing(string agent)
    {
        var result = Run(Input(agent), "started");

        Assert.Equal((0, string.Empty), (result.ExitCode, result.Output));
        Assert.Empty(Calls);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("[1,2]")]
    [InlineData("{\"agent_type\": 5}")]
    public void Bad_input_sends_nothing_and_exits_0(string stdin)
    {
        var result = Run(stdin, "started");

        Assert.Equal((0, string.Empty), (result.ExitCode, result.Output));
        Assert.Empty(Calls);
    }

    [Fact]
    public void An_unknown_kind_sends_nothing()
    {
        Assert.Equal(0, Run(Input("tester"), "progress").ExitCode);
        Assert.Empty(Calls);
    }

    [Fact]
    public void A_failing_shim_is_swallowed_and_a_missing_one_too()
    {
        var failing = Run(Input("tester"), "started", new() { ["CLAUDE_PROJECT_DIR"] = project, ["FAKE_SHIM_FAIL"] = "1" });
        Assert.Equal((0, string.Empty), (failing.ExitCode, failing.Output));
        Assert.Single(Calls);

        File.Delete(Path.Combine(project, ".marstown", "tools", "marstown.ps1"));
        var missing = Run(Input("tester"), "started");
        Assert.Equal((0, string.Empty), (missing.ExitCode, missing.Output));
    }

    [Fact]
    public void A_cwd_that_does_not_exist_reports_from_the_project_folder()
    {
        var stdin = new JsonObject { ["agent_type"] = "tester", ["cwd"] = Path.Combine(project, "gone") }.ToJsonString();

        Run(stdin, "started");

        Assert.Equal(project, Assert.Single(Calls).Split('|', 3)[1].TrimEnd('\\'));
    }

    [Fact]
    public void The_settings_commands_run_the_script_through_PowerShell_and_through_Git_Bash()
    {
        var hooks = JsonNode.Parse(Templates.Bytes(Templates.HookSettings))!["hooks"]!;
        var start = (string)hooks["SubagentStart"]![0]!["hooks"]![0]!["command"]!;

        var viaPowerShell = PowerShell.Run(work, Input("tester"), new() { ["CLAUDE_PROJECT_DIR"] = project }, ["-Command", start]);
        Assert.Equal((0, string.Empty), (viaPowerShell.ExitCode, viaPowerShell.Output.Trim()));
        Assert.Single(Calls);

        const string bash = @"C:\Program Files\Git\bin\bash.exe";
        if (File.Exists(bash))
        {
            var (exit, output) = RunBash(bash, start, work, project, Input("tester", "SubagentStop"));
            Assert.Equal((0, string.Empty), (exit, output.Trim()));
            Assert.Equal(2, Calls.Length);
        }
    }

    [Fact]
    public void The_settings_commands_decode_to_the_hook_script_with_started_and_done_and_always_exit_0()
    {
        var hooks = JsonNode.Parse(Templates.Bytes(Templates.HookSettings))!["hooks"]!.AsObject();

        Assert.Equal(["SubagentStart", "SubagentStop"], hooks.Select(h => h.Key));
        foreach (var (name, kind) in new[] { ("SubagentStart", "started"), ("SubagentStop", "done") })
        {
            var command = (string)hooks[name]![0]!["hooks"]![0]!["command"]!;
            Assert.StartsWith("powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -OutputFormat Text -EncodedCommand ", command, StringComparison.Ordinal);
            var script = Encoding.Unicode.GetString(Convert.FromBase64String(command.Split(' ')[^1]));
            Assert.Contains(@"$env:CLAUDE_PROJECT_DIR '.marstown\tools\marstown-hook.ps1'", script, StringComparison.Ordinal);
            Assert.Contains($"& $p {kind} *> $null", script, StringComparison.Ordinal);
            Assert.EndsWith("exit 0", script, StringComparison.Ordinal);
        }
    }

    private static (int Exit, string Output) RunBash(string bash, string command, string folder, string projectDir, string stdin)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(bash) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = folder };
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add(command);
        psi.Environment["CLAUDE_PROJECT_DIR"] = projectDir;
        using var process = System.Diagnostics.Process.Start(psi)!;
        var output = process.StandardOutput.ReadToEndAsync();
        _ = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(stdin);
        process.StandardInput.Close();
        if (!process.WaitForExit(TimeSpan.FromSeconds(120)))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("bash did not finish in 120 s");
        }

        return (process.ExitCode, output.Result);
    }
}