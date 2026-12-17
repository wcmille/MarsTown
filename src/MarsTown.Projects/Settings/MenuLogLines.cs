namespace MarsTown.Projects.Settings;

/// <summary>The text log lines of the project menu (016 FR-023, data-model "Text log lines"); the game shows them from Watney.</summary>
public static class MenuLogLines
{
    public static string Opened(string name) => $"Opened project {name}.";

    public static string Already(string name) => $"Already using project {name}.";

    public static string Unavailable(string name, string fallback) => $"Remembered project {name} is not available; opened {fallback} instead.";

    public const string SettingsUnreadable = "Settings file could not be read; using the starting folder.";

    public static string NotRemembered(string reason) => $"Could not remember the project: {Sentence(reason)}.";

    public static string SetupFailed(string name, string item, string reason, IReadOnlyCollection<string> leftBehind) =>
        leftBehind.Count == 0
            ? $"Could not set up {name}: {item} failed ({Sentence(reason)}). Nothing was changed."
            : $"Could not set up {name}: {item} failed ({Sentence(reason)}). Left behind: {string.Join(", ", leftBehind)}.";

    public static string Added(int count, string name) => $"Added {count} files to {name}; commit them when you wish.";

    public static string Gone(string name) => $"Project {name} is gone; open another from the menu.";

    public static string SwitchFailed(string name, string reason, string current) => $"Could not open project {name}: {Sentence(reason)}. Still using {current}.";

    /// <summary>The folder name of a path, as the log names a project.</summary>
    public static string NameOf(string path) => Path.GetFileName(Path.TrimEndingDirectorySeparator(path)) is { Length: > 0 } name ? name : path;

    /// <summary>A reason without its own final period, so the template's punctuation is not doubled.</summary>
    private static string Sentence(string reason) => reason.TrimEnd().TrimEnd('.');
}
