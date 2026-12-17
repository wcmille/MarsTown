namespace MarsTown.Projects.Settings;

/// <summary>Where the folder opened at launch came from (data-model "Startup decision").</summary>
public enum StartupSource
{
    Argument,
    Remembered,
    StartingFolder,
}

/// <summary>The folder to open at launch, where it came from, and the one log line to show (none when null).</summary>
public sealed record StartupDecision(string Folder, StartupSource Source, string? Note);

/// <summary>Decides the folder opened at launch (016 US3, FR-011, D1). It reads the settings at most once and never writes.</summary>
public static class StartupResolver
{
    public static StartupDecision Resolve(string? argument, string currentDirectory, ISettingsStore settings, IProjectFileSystem fs)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(fs);
        if (argument is not null)
        {
            return new StartupDecision(argument, StartupSource.Argument, null);
        }

        var read = settings.Read();
        if (read.State is SettingsState.Unreadable or SettingsState.Newer)
        {
            return new StartupDecision(currentDirectory, StartupSource.StartingFolder, MenuLogLines.SettingsUnreadable);
        }

        if (read.Settings.Project is not { } remembered)
        {
            return new StartupDecision(currentDirectory, StartupSource.StartingFolder, null);
        }

        return Discovery.ProjectDiscovery.Check(read.Settings.Root, remembered, fs) is { Setup: not Discovery.ProjectSetup.NoSpecs } project
            ? new StartupDecision(project.Path, StartupSource.Remembered, null)
            : new StartupDecision(currentDirectory, StartupSource.StartingFolder, MenuLogLines.Unavailable(MenuLogLines.NameOf(remembered), MenuLogLines.NameOf(currentDirectory)));
    }
}
