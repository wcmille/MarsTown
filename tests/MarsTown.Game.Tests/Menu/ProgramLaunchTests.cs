using MarsTown.Game.Menu;
using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Scene;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Menu;

/// <summary>016 T036 and T038 (US3 sc.1 to sc.6, FR-011, FR-012, D1, D5, SC-006): what the game opens at launch.</summary>
public sealed class ProgramLaunchTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "marstown-launch-" + Guid.NewGuid().ToString("N"));
    private readonly string start;
    private readonly string alpha;
    private readonly MemoryFileSystem fs = new();
    private readonly CountingSettings settings = new();
    private readonly List<ProjectMenu> started = [];

    public ProgramLaunchTests()
    {
        start = Path.Combine(root, "MarsTownHome");
        alpha = Path.Combine(root, "Alpha");
        foreach (var folder in new[] { start, alpha })
        {
            Directory.CreateDirectory(Path.Combine(folder, "specs", "001-a"));
            File.WriteAllText(Path.Combine(folder, "specs", "001-a", "spec.md"), "# Feature Specification: A\n\n**Status**: Draft\n");
        }

        fs.AddDirectory(Path.Combine(alpha, "specs"));
        fs.AddFile(Path.Combine(alpha, ".git", "HEAD"), "ref: refs/heads/main\n");
        settings.Current = new ProjectSettings(root, alpha, @"C:\Tools\marstown.dll");
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private GameEnvironment Environment(string? cli = @"C:\Tools\marstown.dll") =>
        new(() => settings, fs, start, new TestClock(), cli, started.Add);

    private static List<string> Notes(MapSession session)
    {
        session.Update(TimeSpan.Zero, focused: true);
        return [.. session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text)];
    }

    [Fact]
    public void With_no_argument_the_remembered_project_opens()
    {
        var exit = Program.Run([], TextWriter.Null, Environment());

        Assert.Equal(0, exit);
        var game = Assert.Single(started);
        Assert.Equal(alpha, game.Host.Folder);
        Assert.Equal(1, settings.Reads);
        Assert.Equal(0, settings.Writes);
        Assert.Contains(game.Host.Session.Map.Scene.Primitives, p => p.Part == "menu_button");
    }

    [Fact]
    public void With_no_argument_and_an_unavailable_project_the_starting_folder_opens_with_the_note()
    {
        settings.Current = settings.Current with { Project = Path.Combine(root, "Gone") };

        Program.Run([], TextWriter.Null, Environment());

        var game = Assert.Single(started);
        Assert.Equal(start, game.Host.Folder);
        Assert.Contains("Remembered project Gone is not available; opened MarsTownHome instead.", Notes(game.Host.Session.Map));
    }

    // Performance G1: the opened map reads on the environment's runner, off the game thread on this machine.
    [Fact]
    public void The_opened_map_reads_on_the_environments_runner()
    {
        var work = new HeldWork();

        Program.Run([alpha], TextWriter.Null, Environment() with { Work = work });

        Assert.Same(work, Assert.Single(started).Host.Session.Map.Work);
    }

    // Performance G12: a switch from the opened game's menu runs its steps on the environment's runner.
    [Fact]
    public void A_switch_from_the_opened_menu_runs_on_the_environments_runner()
    {
        var work = new HeldWork();
        Program.Run([alpha], TextWriter.Null, Environment() with { Work = work });

        Assert.Single(started).Do(new MenuAction.Switch(start, Confirmed: false));

        Assert.Equal(1, work.Waiting);
    }

    [Fact]
    public void With_no_settings_file_the_starting_folder_opens_and_nothing_is_written()
    {
        settings.State = SettingsState.Missing;

        Program.Run([], TextWriter.Null, Environment());

        Assert.Equal(start, Assert.Single(started).Host.Folder);
        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void An_argument_opens_that_folder_and_never_reads_or_writes_the_settings()
    {
        Program.Run([alpha], TextWriter.Null, Environment(cli: @"C:\Other\marstown.dll"));

        Assert.Equal(alpha, Assert.Single(started).Host.Folder);
        Assert.Equal((0, 0), (settings.Reads, settings.Writes));
    }

    [Fact]
    public void A_valid_settings_file_with_another_cli_gets_the_running_cli_and_keeps_the_project()
    {
        Program.Run([], TextWriter.Null, Environment(cli: @"C:\New\marstown.dll"));

        Assert.Equal(1, settings.Writes);
        Assert.Equal(new ProjectSettings(root, alpha, @"C:\New\marstown.dll"), settings.Current);
    }

    [Theory]
    [InlineData(SettingsState.Unreadable)]
    [InlineData(SettingsState.Newer)]
    public void An_unreadable_settings_file_is_not_written_at_launch_and_the_note_shows(SettingsState state)
    {
        settings.State = state;

        Program.Run([], TextWriter.Null, Environment(cli: @"C:\New\marstown.dll"));

        Assert.Equal(0, settings.Writes);
        Assert.Contains("Settings file could not be read; using the starting folder.", Notes(Assert.Single(started).Host.Session.Map));
    }

    [Fact]
    public void The_render_commands_construct_no_settings_store()
    {
        var output = Path.Combine(root, "sheet.png");
        var environment = new GameEnvironment(() => throw new InvalidOperationException("the settings were touched"), fs, start, new TestClock(), null, started.Add);

        Assert.Equal(0, Program.Run(["--render-sheet", output], TextWriter.Null, environment));
        Assert.Equal(0, Program.Run(["--render", Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"), output], TextWriter.Null, environment));
        Assert.Empty(started);
    }

    [Fact]
    public void The_render_command_does_not_create_the_settings_folder()
    {
        var local = Path.Combine(root, "local");
        Directory.CreateDirectory(local);
        var saved = System.Environment.GetEnvironmentVariable("LOCALAPPDATA");
        try
        {
            System.Environment.SetEnvironmentVariable("LOCALAPPDATA", local);
            Assert.Equal(0, Program.Run(["--render-sheet", Path.Combine(root, "sheet.png")], TextWriter.Null));
        }
        finally
        {
            System.Environment.SetEnvironmentVariable("LOCALAPPDATA", saved);
        }

        Assert.False(Directory.Exists(Path.Combine(local, "MarsTown")));
    }

    [Fact]
    public void The_usage_names_the_folder_as_optional()
    {
        var error = new StringWriter();

        Assert.Equal(2, Program.Run(["--bogus"], error, Environment()));

        Assert.Contains("| [<folder>]", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_batch_file_no_longer_passes_its_own_folder_and_still_passes_the_first_argument()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        var bat = File.ReadAllText(Path.Combine(dir!.FullName, "MarsTown.bat"));

        Assert.DoesNotContain("%~dp0.", bat, StringComparison.Ordinal);
        Assert.Contains("%~1", bat, StringComparison.Ordinal);
    }
}
