namespace MarsTown.Scene;

/// <summary>Decides whether a folder is a project folder the game can show (FR-009). It only reads.</summary>
public static class FolderCheck
{
    public const string NotAProjectFolder = "This is not a project folder MarsTown can show: no specs directory found.";

    /// <summary>
    /// Null when the folder has a specs directory, else the plain message to show. Scene references no project, so this
    /// keeps its own copy of the layout rule; callers that can see <c>MarsTown.Colony.Sources.SpecLayout</c> pass
    /// <c>SpecLayout.HasSpecs</c> to the overload instead.
    /// </summary>
    public static string? Check(string folder) => Check(folder, f => Directory.Exists(Path.Combine(f, "specs")));

    /// <summary>Null when <paramref name="hasSpecs"/> says the folder has specs, else the plain message to show.</summary>
    public static string? Check(string folder, Func<string, bool> hasSpecs)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(hasSpecs);
        return hasSpecs(folder) ? null : NotAProjectFolder;
    }
}
