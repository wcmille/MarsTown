namespace MarsTown.Scene;

/// <summary>Decides whether a folder is a project folder the game can show (FR-009). It only reads, and takes the layout rule from its caller: Scene references no project.</summary>
public static class FolderCheck
{
    public const string NotAProjectFolder = "This is not a project folder MarsTown can show: no specs directory found.";

    /// <summary>Null when <paramref name="hasSpecs"/> says the folder has specs, else the plain message to show.</summary>
    public static string? Check(string folder, Func<string, bool> hasSpecs)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(hasSpecs);
        return hasSpecs(folder) ? null : NotAProjectFolder;
    }
}
