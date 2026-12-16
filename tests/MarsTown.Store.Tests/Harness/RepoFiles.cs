namespace MarsTown.Store.Tests.Harness;

/// <summary>Files of this repository (the one under test), found from the test assembly's folder.</summary>
public static class RepoFiles
{
    public static string Root { get; } = FindRoot();

    public static string PathOf(string relative) => Path.Combine(Root, relative);

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("MarsTown.sln not found above " + AppContext.BaseDirectory);
    }
}
