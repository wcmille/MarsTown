using MarsTown.Projects.Settings;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>016 T010 (US3 sc.1 to sc.4 and sc.7, FR-011, D1, SC-003): which folder opens at launch.</summary>
public sealed class StartupResolverTests
{
    private const string Root = ProjectDiscoveryTests.Root;
    private const string Start = @"C:\Tools\MarsTown";

    private readonly MemoryFileSystem fs = new();
    private readonly CountingSettings settings = new();

    public StartupResolverTests()
    {
        fs.AddDirectory(Root);
        ProjectDiscoveryTests.Repo(fs, "Alpha", manifest: true, database: true);
        ProjectDiscoveryTests.Repo(fs, "Bare", specs: false);
        ProjectDiscoveryTests.Repo(fs, "Linked");
        fs.ReparsePoints.Add(Path.Combine(Root, "Linked"));
        fs.AddDirectory(Path.Combine(Root, "NoGit", "specs"));
        fs.AddDirectory(@"C:\Elsewhere\Beta\specs");
        fs.AddFile(@"C:\Elsewhere\Beta\.git\HEAD", "ref");
    }

    private StartupDecision Resolve(string? argument = null) => StartupResolver.Resolve(argument, Start, settings, fs);

    [Fact]
    public void An_argument_wins_and_the_settings_are_never_read_or_written()
    {
        settings.Current = settings.Current with { Project = Path.Combine(Root, "Alpha") };

        var decision = Resolve(@"C:\Somewhere\Else");

        Assert.Equal(new StartupDecision(@"C:\Somewhere\Else", StartupSource.Argument, null), decision);
        Assert.Equal((0, 0), (settings.Reads, settings.Writes));
    }

    [Fact]
    public void A_valid_remembered_project_is_opened()
    {
        settings.Current = settings.Current with { Project = Path.Combine(Root, "Alpha") };

        var decision = Resolve();

        Assert.Equal(new StartupDecision(Path.Combine(Root, "Alpha"), StartupSource.Remembered, null), decision);
        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void No_settings_file_opens_the_starting_folder_with_no_note_and_no_write()
    {
        settings.State = SettingsState.Missing;

        Assert.Equal(new StartupDecision(Start, StartupSource.StartingFolder, null), Resolve());
        Assert.Equal(0, settings.Writes);
    }

    [Theory]
    [InlineData(@"C:\GitProjects\Gone", "Gone")]
    [InlineData(@"C:\GitProjects\NoGit", "NoGit")]
    [InlineData(@"C:\GitProjects\Bare", "Bare")]
    [InlineData(@"C:\Elsewhere\Beta", "Beta")]
    [InlineData(@"C:\GitProjects\Linked", "Linked")]
    [InlineData(@"C:\GitProjects", "GitProjects")]
    [InlineData(@"C:\GitProjects\..\GitProjects\Alpha", "Alpha")]
    public void An_unavailable_remembered_project_falls_back_to_the_starting_folder_with_one_note(string remembered, string name)
    {
        settings.Current = settings.Current with { Project = remembered };

        var decision = Resolve();

        Assert.Equal(new StartupDecision(Start, StartupSource.StartingFolder, $"Remembered project {name} is not available; opened MarsTown instead."), decision);
        Assert.Equal(0, settings.Writes);
    }

    [Theory]
    [InlineData(SettingsState.Unreadable)]
    [InlineData(SettingsState.Newer)]
    public void An_unreadable_or_newer_settings_file_opens_the_starting_folder_with_its_note(SettingsState state)
    {
        settings.State = state;

        Assert.Equal(new StartupDecision(Start, StartupSource.StartingFolder, "Settings file could not be read; using the starting folder."), Resolve());
        Assert.Equal(0, settings.Writes);
    }

    [Fact]
    public void A_remembered_project_is_checked_against_the_remembered_root()
    {
        fs.AddDirectory(@"D:\Work");
        fs.AddDirectory(@"D:\Work\Gamma\specs");
        fs.AddFile(@"D:\Work\Gamma\.git\HEAD", "ref");
        settings.Current = new ProjectSettings(@"D:\Work", @"D:\Work\Gamma", null);

        Assert.Equal(StartupSource.Remembered, Resolve().Source);
    }
}
