namespace MarsTown.Docs.Tests.Harness;

public static class RepositoryPaths
{
    /// <summary>The folder holding MarsTown.sln, found above the test output folder.</summary>
    public static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("MarsTown.sln not found above the test output folder");
    }
}
