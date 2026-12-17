namespace MarsTown.Projects.Tests.Harness;

/// <summary>Files of this (MarsTown) repository, found by walking up from the test's folder to <c>MarsTown.sln</c>.</summary>
public static class RepositoryFiles
{
    public static string Root { get; } = FindRoot();

    public static string Path(string relative) => System.IO.Path.Combine(Root, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));

    public static byte[] Bytes(string relative) => File.ReadAllBytes(Path(relative));

    public static string Text(string relative) => File.ReadAllText(Path(relative));

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(System.IO.Path.Combine(dir.FullName, "MarsTown.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("MarsTown.sln not found above the test folder");
    }
}
