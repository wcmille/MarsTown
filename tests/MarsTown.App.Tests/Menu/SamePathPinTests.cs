using MarsTown.Game.Menu;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Settings;

namespace MarsTown.Game.Tests.Menu;

/// <summary>
/// Pins how the menu decides two paths are one folder before its two copies are merged: the dialog marks the current
/// project's row (<see cref="ProjectMenuController.Open"/>) and the settings skip the write of the project they already
/// remember (<see cref="MenuSettings.Remember"/>). Both compare full paths without a trailing separator, ignoring case.
/// </summary>
public sealed class SamePathPinTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "marstown-same-path-pin");
    private static readonly string Beta = Path.Combine(Root, "Beta");

    /// <summary>Spellings of <see cref="Beta"/> that name the same folder.</summary>
    public static TheoryData<string> SameFolder() =>
    [
        Beta,
        Beta + Path.DirectorySeparatorChar,
        Beta.ToUpperInvariant(),
        Path.Combine(Root, "Alpha", "..", "Beta"),
        Path.GetRelativePath(Environment.CurrentDirectory, Beta),
    ];

    /// <summary>Paths of other folders.</summary>
    public static TheoryData<string> OtherFolder() =>
    [
        Path.Combine(Root, "Beta2"),
        Path.Combine(Root, "Beta", "Inner"),
        Root,
    ];

    private static bool MarkedCurrent(string current)
    {
        var menu = new ProjectMenuController(new Source(current));
        menu.Open();
        return menu.State.Rows.Single(r => r.Name == "Beta").IsCurrent;
    }

    private static int WritesToRemember(string project)
    {
        var store = new Settings(new ProjectSettings(Root, Beta, null));
        new MenuSettings(store, null).Remember(project);
        return store.Writes;
    }

    [Theory]
    [MemberData(nameof(SameFolder))]
    public void The_dialog_marks_the_row_of_the_current_folder_however_it_is_spelled(string current)
    {
        Assert.True(MarkedCurrent(current));
    }

    [Theory]
    [MemberData(nameof(OtherFolder))]
    public void The_dialog_marks_no_row_for_another_folder(string current)
    {
        Assert.False(MarkedCurrent(current));
    }

    [Theory]
    [MemberData(nameof(SameFolder))]
    public void The_settings_do_not_write_the_remembered_folder_however_it_is_spelled(string project)
    {
        Assert.Equal(0, WritesToRemember(project));
    }

    [Theory]
    [MemberData(nameof(OtherFolder))]
    public void The_settings_write_another_folder(string project)
    {
        Assert.Equal(1, WritesToRemember(project));
    }

    private sealed class Source(string current) : IProjectMenuSource
    {
        public MenuListing List() =>
            new(new DiscoveryResult([new ProjectCandidate("Alpha", Path.Combine(Root, "Alpha"), false, ProjectSetup.Ready), new ProjectCandidate("Beta", Beta, false, ProjectSetup.Ready)], null), Root, current);

        public SetupLinesResult SetupLines(string path) => SetupLinesResult.FromLines([]);
    }

    private sealed class Settings(ProjectSettings current) : ISettingsStore
    {
        public int Writes { get; private set; }

        public SettingsRead Read() => new(SettingsState.Valid, current);

        public SettingsWrite Write(ProjectSettings settings)
        {
            Writes++;
            return new SettingsWrite(true, null);
        }
    }
}
