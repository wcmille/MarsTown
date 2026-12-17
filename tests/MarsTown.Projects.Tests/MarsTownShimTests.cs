using MarsTown.Cli;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Projects.Tests;

/// <summary>
/// T024b (contracts/provisioning.md "Agent channel", FR-027, SC-009, D5): <c>.marstown/tools/marstown.ps1</c> run
/// under Windows PowerShell. The tests that start the real CLI are Slow.
/// </summary>
public sealed class MarsTownShimTests : IDisposable
{
    private const string Report = """{"template_version":2,"actor":"agent","agent":"Hodor","kind":"started","feature":"001-a","message":"through the shim"}""";

    private readonly string localAppData = Path.Combine(Path.GetTempPath(), "marstown-tests", "appdata-" + Guid.NewGuid().ToString("N"));
    private readonly FixtureRepo repo = new();

    public MarsTownShimTests() => Directory.CreateDirectory(localAppData);

    public void Dispose()
    {
        repo.Dispose();
        try
        {
            Directory.Delete(localAppData, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
    }

    private static string Cli => typeof(MarsTownCommand).Assembly.Location;

    private void Settings(string json)
    {
        Directory.CreateDirectory(Path.Combine(localAppData, "MarsTown"));
        File.WriteAllText(Path.Combine(localAppData, "MarsTown", "settings.json"), json);
    }

    private string InstallShim(string folder)
    {
        var tools = Path.Combine(folder, ".marstown", "tools");
        Directory.CreateDirectory(tools);
        var shim = Path.Combine(tools, "marstown.ps1");
        File.WriteAllBytes(shim, Templates.Bytes(Templates.Shim));
        return shim;
    }

    private PowerShell.Result RunShim(string folder, string? stdin, params string[] args) =>
        PowerShell.Run(folder, stdin, new() { ["LOCALAPPDATA"] = localAppData }, ["-File", InstallShim(folder), .. args]);

    [Theory]
    [InlineData(null)]
    [InlineData("""{ "version": 1, "root": "C:\\GitProjects" }""")]
    [InlineData("""{ "version": 1, "cli": "C:\\nowhere\\marstown.dll" }""")]
    [InlineData("not json")]
    public void Without_a_usable_cli_it_exits_2_with_one_line(string? settings)
    {
        if (settings is not null)
        {
            Settings(settings);
        }

        var result = RunShim(repo.MainPath, Report, "report");

        Assert.Equal(2, result.ExitCode);
        Assert.Equal("MarsTown is not installed on this machine: start MarsTown once", result.Error.Trim());
        Assert.Equal(string.Empty, result.Output);
        Assert.False(File.Exists(repo.DatabasePath));
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void Arguments_standard_input_folder_and_exit_code_pass_through_to_the_cli()
    {
        Settings($$"""{ "version": 1, "cli": {{System.Text.Json.JsonSerializer.Serialize(Cli)}} }""");

        var stored = RunShim(repo.MainPath, Report, "report");
        var rejected = RunShim(repo.MainPath, """{"template_version":2,"actor":"agent","agent":"Hodor","kind":"dance"}""", "report");
        var unknown = RunShim(repo.MainPath, null, "no-such-subcommand");

        Assert.Equal(0, stored.ExitCode);
        Assert.Contains("\"stored\"", stored.Output, StringComparison.Ordinal);
        Assert.Equal(1, rejected.ExitCode);
        Assert.Equal(2, unknown.ExitCode);
        Assert.Contains("unknown subcommand", unknown.Output, StringComparison.Ordinal);
        Assert.Contains("no-such-subcommand", unknown.Output, StringComparison.Ordinal);
        Assert.Equal([("Hodor", "through the shim", repo.MainPath)], Events(repo.DatabasePath));
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void A_report_from_a_worktree_of_B_goes_to_B_whatever_project_the_settings_remember()
    {
        using var a = new FixtureRepo();
        Settings($$"""{ "version": 1, "root": {{System.Text.Json.JsonSerializer.Serialize(Path.GetDirectoryName(a.MainPath))}}, "project": {{System.Text.Json.JsonSerializer.Serialize(a.MainPath)}}, "cli": {{System.Text.Json.JsonSerializer.Serialize(Cli)}} }""");
        var worktree = repo.AddWorktree("b2", "b2");

        var fromMain = RunShim(repo.MainPath, Report, "report");
        var fromWorktree = RunShim(worktree, Report, "report");

        Assert.Equal(0, fromMain.ExitCode);
        Assert.Equal(0, fromWorktree.ExitCode);
        Assert.Equal([repo.MainPath, worktree], Events(repo.DatabasePath).Select(e => e.Worktree));
        Assert.False(File.Exists(a.DatabasePath));
    }

    private static List<(string Agent, string Message, string Worktree)> Events(string database)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT agent, message, worktree_path FROM events ORDER BY id;";
        using var reader = command.ExecuteReader();
        var rows = new List<(string, string, string)>();
        while (reader.Read())
        {
            rows.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        return rows;
    }
}
