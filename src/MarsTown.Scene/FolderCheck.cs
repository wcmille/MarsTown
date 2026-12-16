namespace MarsTown.Scene;

/// <summary>Decides whether a folder is a project folder the game can show (FR-009). It only reads.</summary>
public static class FolderCheck
{
    public const string NotAProjectFolder = "This is not a project folder MarsTown can show: no specs directory found.";

    /// <summary>Null when the folder has a specs directory, else the plain message to show.</summary>
    public static string? Check(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        return Directory.Exists(Path.Combine(folder, "specs")) ? null : NotAProjectFolder;
    }
}
