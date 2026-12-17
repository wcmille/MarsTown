namespace MarsTown.Projects.Settings;

/// <summary>The content of <c>settings.json</c> that MarsTown uses (data-model.md): the projects root, the remembered project and the CLI path (D5).</summary>
public sealed record ProjectSettings(string Root, string? Project, string? Cli)
{
    public const string DefaultRoot = @"C:\GitProjects";

    public static ProjectSettings Default { get; } = new(DefaultRoot, null, null);
}

/// <summary>What the file was found to be (data-model States).</summary>
public enum SettingsState
{
    Missing,
    Valid,
    Unreadable,
    Newer,
}

/// <summary>A read: the state and the settings (the defaults unless the file is valid).</summary>
public sealed record SettingsRead(SettingsState State, ProjectSettings Settings);

/// <summary>A write: whether it worked and, when not, why.</summary>
public sealed record SettingsWrite(bool Ok, string? Reason);

/// <summary>The machine's MarsTown settings (FR-010, FR-013).</summary>
public interface ISettingsStore
{
    SettingsRead Read();

    SettingsWrite Write(ProjectSettings settings);
}
