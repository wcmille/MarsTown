using System.Text.Json.Nodes;
using MarsTown.Cli;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>
/// Pins the error document of <c>marstown</c> and of <c>marstown project</c> before they are written once: one line
/// of compact JSON with <c>status</c> then <c>message</c>, or <c>error &lt;message&gt;</c> for a plain provision.
/// </summary>
public sealed class CliErrorPinTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly CountingSettings settings = new();

    public void Dispose() => repo.Dispose();

    private (int Exit, string Output) Run(params string[] args)
    {
        using var output = new StringWriter();
        var environment = new ProjectEnvironment(PhysicalProjectFileSystem.Instance, settings, "marstown.dll", new GitRepositoryProbe(), new ColonyStoreProvisioner(new TestClock()));
        var exit = MarsTownCommand.Run(args, new StringReader(string.Empty), output, repo.OutsidePath, new TestClock(), environment);
        return (exit, output.ToString());
    }

    private static string ErrorLine(string message) => $$"""{"status":"error","message":{{JsonValue.Create(message).ToJsonString()}}}""" + Environment.NewLine;

    [Fact]
    public void An_unknown_subcommand_writes_one_error_line()
    {
        var (exit, output) = Run("nonsense");

        Assert.Equal((2, ErrorLine("unknown subcommand 'nonsense'; known subcommands: report, query, act, sync-status, tools, project")), (exit, output));
    }

    [Fact]
    public void A_provision_with_json_of_an_unusable_folder_writes_the_same_error_line()
    {
        var (exit, output) = Run("project", "provision", repo.OutsidePath, "--json");

        var message = JsonNode.Parse(output)!["message"]!.GetValue<string>();
        Assert.EndsWith("' is not a git repository", message, StringComparison.Ordinal);
        Assert.Equal((2, ErrorLine(message)), (exit, output));
    }

    [Fact]
    public void A_plain_provision_of_an_unusable_folder_writes_error_and_the_message()
    {
        var (exit, output) = Run("project", "provision", repo.OutsidePath);

        Assert.Equal(2, exit);
        Assert.StartsWith("error '", output, StringComparison.Ordinal);
        Assert.EndsWith("' is not a git repository" + Environment.NewLine, output, StringComparison.Ordinal);
    }

    [Fact]
    public void An_uninstall_of_the_remembered_project_writes_the_same_error_line()
    {
        settings.Current = settings.Current with { Project = repo.MainPath };

        var (exit, output) = Run("project", "uninstall", repo.MainPath);

        var message = JsonNode.Parse(output)!["message"]!.GetValue<string>();
        Assert.EndsWith("' is the project MarsTown remembers; close it in MarsTown or use --force", message, StringComparison.Ordinal);
        Assert.Equal((2, ErrorLine(message)), (exit, output));
    }
}
