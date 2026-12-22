namespace MarsTown.Colony.Sources;

/// <summary>
/// Where a project keeps its specs, the one owner of that rule: a <c>specs/</c> folder in the project folder with one
/// folder per spec, which holds <c>spec.md</c>, <c>plan.md</c> and <c>tasks.md</c>. A <c>specs</c> file is no specs folder.
/// </summary>
public static class SpecLayout
{
    public const string FolderName = "specs";
    public const string SpecFileName = "spec.md";
    public const string PlanFileName = "plan.md";
    public const string TasksFileName = "tasks.md";

    /// <summary>The specs folder of <paramref name="project"/>, whether or not it exists.</summary>
    public static string SpecsFolder(string project) => Path.Combine(project, FolderName);

    /// <summary>True when <paramref name="project"/> has a specs folder: the test for a project the colony can open.</summary>
    public static bool HasSpecs(string project) => HasSpecs(project, Directory.Exists);

    /// <summary>
    /// The same test asked through <paramref name="directoryExists"/>, for callers that reach the disk only through their
    /// own file system port.
    /// </summary>
    public static bool HasSpecs(string project, Func<string, bool> directoryExists) => directoryExists(SpecsFolder(project));

    /// <summary>The <c>spec.md</c> of spec folder <paramref name="id"/> in <paramref name="project"/>.</summary>
    public static string SpecFile(string project, string id) => Path.Combine(SpecsFolder(project), id, SpecFileName);

    /// <summary>Spec folder <paramref name="id"/> as git and messages name it: relative, with forward slashes.</summary>
    public static string RelativeFolder(string id) => $"{FolderName}/{id}";

    /// <summary>The <c>spec.md</c> of spec folder <paramref name="id"/> as git and messages name it.</summary>
    public static string RelativeSpecFile(string id) => $"{RelativeFolder(id)}/{SpecFileName}";
}
