using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MarsTown.Cli;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>
/// T050 and T026d (FR-030, FR-031, FR-029, US8 sc.1 to sc.3, sc.6, sc.7, US7 sc.2 to sc.6): the commands
/// <c>marstown project provision &lt;folder&gt; [--check] [--json]</c> and <c>marstown project uninstall</c> on real
/// temporary git repositories, with the settings in a temporary folder.
/// </summary>
public sealed partial class ProjectCommandTests : IDisposable
{
    private const string Cli = @"D:\MarsTown\marstown.dll";
    private readonly FixtureRepo repo = new();
    private readonly CountingSettings settings = new();

    public ProjectCommandTests() => File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "001-a")).FullName, "spec.md"), "# Feature Specification: A\n\n**Status**: Implemented\n");

    public void Dispose() => repo.Dispose();

    private (int Exit, string Output) RunIn(string? stdin, string currentDirectory, IProjectFileSystem? fs, params string[] args)
    {
        using var output = new StringWriter();
        var environment = new ProjectEnvironment(fs ?? PhysicalProjectFileSystem.Instance, settings, Cli, new GitRepositoryProbe(), new ColonyStoreProvisioner(new TestClock()));
        var exit = MarsTownCommand.Run(args, new StringReader(stdin ?? string.Empty), output, currentDirectory, new TestClock(), environment);
        return (exit, output.ToString());
    }

    private (int Exit, string Output) Run(params string[] args) => RunIn(null, repo.OutsidePath, null, args);

    private static string[] Lines(string output) => output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private string InRepo(string relative) => Path.Combine(repo.MainPath, relative.Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void Provision_prints_one_result_line_per_item_and_exits_0()
    {
        var (exit, output) = Run("project", "provision", repo.MainPath);

        Assert.Equal(0, exit);
        Assert.All(Lines(output), line => Assert.Matches(ResultLine(), line));
        Assert.Contains("created P1 .claude/agents/picard.md", output, StringComparison.Ordinal);
        Assert.Contains("needs-manual P7 .gitignore add to .gitignore: dev_tools/", output, StringComparison.Ordinal);
        Assert.True(File.Exists(InRepo(".marstown/manifest.json")));
        Assert.True(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void A_second_run_skips_every_item_and_a_check_after_it_prints_only_would_skip_and_would_need_manual()
    {
        Run("project", "provision", repo.MainPath);
        var manifest = File.GetLastWriteTimeUtc(InRepo(".marstown/manifest.json"));

        var (exit, output) = Run("project", "provision", repo.MainPath);
        var (checkExit, check) = Run("project", "provision", repo.MainPath, "--check");

        Assert.Equal(0, exit);
        Assert.All(Lines(output), line => Assert.Matches("^(skipped|needs-manual) ", line));
        Assert.Equal(0, checkExit);
        Assert.All(Lines(check), line => Assert.Matches("^(would-skip|would-need-manual) ", line));
        Assert.Equal(manifest, File.GetLastWriteTimeUtc(InRepo(".marstown/manifest.json")));
    }

    [Fact]
    public void Check_writes_nothing_at_all_and_prints_would_results()
    {
        var before = Directory.EnumerateFileSystemEntries(repo.MainPath, "*", SearchOption.AllDirectories).Order().ToList();

        var (exit, output) = Run("project", "provision", repo.MainPath, "--check");

        Assert.Equal(0, exit);
        Assert.All(Lines(output), line => Assert.Matches("^would-(create|skip|need-manual) P", line));
        Assert.Equal(before, Directory.EnumerateFileSystemEntries(repo.MainPath, "*", SearchOption.AllDirectories).Order());
        Assert.False(File.Exists(repo.DatabasePath));
        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void Json_prints_the_project_the_outcome_and_the_items()
    {
        var (exit, output) = Run("project", "provision", repo.MainPath, "--json");

        Assert.Equal(0, exit);
        var json = JsonNode.Parse(output)!;
        Assert.True(json["ok"]!.GetValue<bool>());
        Assert.Equal(repo.MainPath, json["project"]!.GetValue<string>());
        var first = json["items"]!.AsArray()[0]!;
        Assert.Equal(["result", "id", "path", "detail"], first.AsObject().Select(p => p.Key));
        Assert.Empty(json["leftBehind"]!.AsArray());
    }

    [Fact]
    public void A_folder_that_is_not_a_repository_or_has_no_specs_exits_2_and_writes_nothing()
    {
        Directory.CreateDirectory(Path.Combine(repo.OutsidePath, "specs"));
        var bare = Path.Combine(repo.Root, "bare");
        Directory.CreateDirectory(bare);
        FixtureRepo.Git(bare, "init", "-q");

        var (outside, outsideText) = Run("project", "provision", repo.OutsidePath);
        var (noSpecs, noSpecsText) = Run("project", "provision", bare);

        Assert.Equal(2, outside);
        Assert.Contains("not a git repository", outsideText, StringComparison.Ordinal);
        Assert.Equal(2, noSpecs);
        Assert.Contains("has no specs folder", noSpecsText, StringComparison.Ordinal);
        Assert.Equal(["specs"], Directory.EnumerateFileSystemEntries(repo.OutsidePath).Select(Path.GetFileName));
        Assert.Equal([".git"], Directory.EnumerateFileSystemEntries(bare).Select(Path.GetFileName));
        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void A_failed_item_exits_1_and_rolls_back()
    {
        var failing = new FailingFileSystem(path => path.EndsWith("log-quota.ps1", StringComparison.OrdinalIgnoreCase));

        var (exit, output) = RunIn(null, repo.OutsidePath, failing, "project", "provision", repo.MainPath);

        Assert.Equal(1, exit);
        Assert.Contains("failed P6 .marstown/tools/log-quota.ps1 injected", output, StringComparison.Ordinal);
        Assert.False(Directory.Exists(InRepo(".marstown")));
        Assert.False(Directory.Exists(InRepo(".claude")));
        Assert.False(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void The_cli_path_is_recorded_once_when_it_differs()
    {
        Run("project", "provision", repo.MainPath);
        Run("project", "provision", repo.MainPath);

        Assert.Equal(1, settings.Writes);
        Assert.Equal(Cli, settings.Current.Cli);
    }

    [Fact]
    public void A_relative_folder_is_taken_from_the_current_directory()
    {
        var (exit, _) = RunIn(null, repo.Root, null, "project", "provision", "main", "--check");

        Assert.Equal(0, exit);
    }

    [Fact]
    public void Help_names_both_project_commands()
    {
        var (_, help) = Run("--help");

        Assert.Contains("marstown project provision <folder> [--check] [--json]", help, StringComparison.Ordinal);
        Assert.Contains("marstown project uninstall [<folder>] [--remove-store] [--force]", help, StringComparison.Ordinal);
    }

    [Fact]
    public void Uninstall_in_the_project_removes_what_provision_added_and_keeps_the_database()
    {
        var before = Directory.EnumerateFileSystemEntries(repo.MainPath, "*", SearchOption.AllDirectories).Where(p => !p.Contains(".git", StringComparison.Ordinal)).Order().ToList();
        Run("project", "provision", repo.MainPath);

        var (exit, output) = RunIn(null, repo.MainPath, null, "project", "uninstall");

        Assert.Equal(0, exit);
        Assert.True(JsonNode.Parse(output)!["ok"]!.GetValue<bool>());
        Assert.Equal(before, Directory.EnumerateFileSystemEntries(repo.MainPath, "*", SearchOption.AllDirectories).Where(p => !p.Contains(".git", StringComparison.Ordinal)).Order());
        Assert.True(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void Uninstall_exits_1_when_an_edited_item_is_kept()
    {
        Run("project", "provision", repo.MainPath);
        File.AppendAllText(InRepo(".claude/agents/picard.md"), "edited\n");

        var (exit, output) = Run("project", "uninstall", repo.MainPath);

        Assert.Equal(1, exit);
        Assert.Contains("KeepEdited", output, StringComparison.Ordinal);
        Assert.True(File.Exists(InRepo(".claude/agents/picard.md")));
    }

    [Fact]
    public void Uninstall_refuses_the_remembered_project_without_force()
    {
        Run("project", "provision", repo.MainPath);
        settings.Current = settings.Current with { Project = repo.MainPath.ToUpperInvariant() };

        var (refused, text) = Run("project", "uninstall", repo.MainPath);
        var (forced, _) = Run("project", "uninstall", repo.MainPath, "--force");

        Assert.Equal(2, refused);
        Assert.Contains("--force", text, StringComparison.Ordinal);
        Assert.Equal(0, forced);
        Assert.False(File.Exists(InRepo(".marstown/manifest.json")));
    }

    [Fact]
    public void Remove_store_deletes_the_database_only_after_yes_on_standard_input()
    {
        Run("project", "provision", repo.MainPath);

        var (_, unconfirmed) = RunIn("no", repo.OutsidePath, null, "project", "uninstall", repo.MainPath, "--remove-store");
        Assert.True(File.Exists(repo.DatabasePath));
        Assert.Contains("not confirmed", unconfirmed, StringComparison.Ordinal);

        Run("project", "provision", repo.MainPath);
        var (exit, output) = RunIn("yes\n", repo.OutsidePath, null, "project", "uninstall", repo.MainPath, "--remove-store");
        Assert.Equal(0, exit);
        Assert.True(JsonNode.Parse(output)!["storeRemoved"]!.GetValue<bool>());
        Assert.False(File.Exists(repo.DatabasePath));
    }

    [Fact]
    public void Uninstall_with_no_manifest_deletes_nothing_and_exits_2()
    {
        var (exit, output) = Run("project", "uninstall", repo.MainPath);

        Assert.Equal(2, exit);
        Assert.Contains("no MarsTown manifest", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Remove_store_does_not_read_standard_input_when_uninstall_is_refused()
    {
        using var output = new StringWriter();
        var reader = new TrackingReader();
        var environment = new ProjectEnvironment(PhysicalProjectFileSystem.Instance, settings, Cli, new GitRepositoryProbe(), new ColonyStoreProvisioner(new TestClock()));

        var exit = MarsTownCommand.Run(["project", "uninstall", repo.MainPath, "--remove-store"], reader, output, repo.OutsidePath, new TestClock(), environment);

        Assert.Equal(2, exit);
        Assert.False(reader.ReadCalled);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_folder_argument_exits_2_instead_of_using_the_current_directory(string folder)
    {
        var (exit, output) = RunIn(null, repo.MainPath, null, "project", "provision", folder, "--check");

        Assert.Equal(2, exit);
        Assert.Contains("error", output, StringComparison.Ordinal);
    }

    [Fact]
    public void An_invalid_folder_path_exits_2_with_error()
    {
        var (exit, output) = RunIn(null, repo.MainPath, null, "project", "provision", "a\0b", "--check");

        Assert.Equal(2, exit);
        Assert.Contains("the folder is not a valid path", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("a\0b")]
    public void Invalid_paths_in_settings_do_not_crash_uninstall_or_provision(string badPath)
    {
        settings.Current = settings.Current with { Project = badPath, Cli = badPath };

        var (provisionExit, _) = Run("project", "provision", repo.MainPath);
        var (uninstallExit, _) = Run("project", "uninstall", repo.MainPath);

        Assert.Equal(0, provisionExit);
        Assert.Equal(0, uninstallExit);
    }

    [Fact]
    public void The_command_names_no_project()
    {
        var text = File.ReadAllText(RepositoryFiles.Path("src/MarsTown.Cli/ProjectCommand.cs"));

        Assert.DoesNotContain("Starcross", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GitProjects", text, StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"^(created|skipped|needs-manual) P\d+ \S+")]
    private static partial Regex ResultLine();

    /// <summary>A reader that records whether a line was read from standard input.</summary>
    private sealed class TrackingReader : TextReader
    {
        public bool ReadCalled { get; private set; }

        public override string? ReadLine()
        {
            ReadCalled = true;
            return "no";
        }
    }

    /// <summary>A settings store in memory that counts its writes.</summary>
    private sealed class CountingSettings : ISettingsStore
    {
        public ProjectSettings Current { get; set; } = ProjectSettings.Default;

        public SettingsState State { get; private set; } = SettingsState.Missing;

        public int Writes { get; private set; }

        public SettingsRead Read() => new(State, Current);

        public SettingsWrite Write(ProjectSettings settings)
        {
            Writes++;
            Current = settings;
            State = SettingsState.Valid;
            return new SettingsWrite(true, null);
        }
    }

    /// <summary>The real disk, except that moving a file into a matching path fails.</summary>
    private sealed class FailingFileSystem(Func<string, bool> failMove) : IProjectFileSystem
    {
        private readonly PhysicalProjectFileSystem disk = PhysicalProjectFileSystem.Instance;

        public bool FileExists(string path) => disk.FileExists(path);

        public bool DirectoryExists(string path) => disk.DirectoryExists(path);

        public long FileLength(string path) => disk.FileLength(path);

        public byte[] ReadAllBytes(string path) => disk.ReadAllBytes(path);

        public void WriteAllBytes(string path, byte[] content) => disk.WriteAllBytes(path, content);

        public void Move(string source, string target, bool overwrite)
        {
            if (failMove(target))
            {
                throw new IOException("injected failure");
            }

            disk.Move(source, target, overwrite);
        }

        public void Copy(string source, string target, bool overwrite) => disk.Copy(source, target, overwrite);

        public void CreateDirectory(string path) => disk.CreateDirectory(path);

        public void DeleteFile(string path) => disk.DeleteFile(path);

        public void DeleteEmptyDirectory(string path) => disk.DeleteEmptyDirectory(path);

        public bool IsDirectoryEmpty(string path) => disk.IsDirectoryEmpty(path);

        public IReadOnlyList<string> ChildDirectories(string path) => disk.ChildDirectories(path);

        public bool IsReparsePoint(string path) => disk.IsReparsePoint(path);

        public byte[] ReadPrefix(string path, int count) => disk.ReadPrefix(path, count);
    }
}
