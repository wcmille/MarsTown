namespace MarsTown.Projects.Tests;

/// <summary>
/// Pins how the project commands and provisioning decide two paths are one folder before they share the comparison:
/// the uninstall refusal of the remembered project, the CLI path record, and provisioning's top-folder check. Each
/// compares full paths without a trailing separator, ignoring case; the command's blank and invalid paths match nothing.
/// </summary>
public sealed partial class ProjectCommandTests
{
    [Theory]
    [InlineData("trailing")]
    [InlineData("dotdot")]
    [InlineData("relative")]
    public void Uninstall_refuses_the_remembered_project_however_it_is_spelled(string spelling)
    {
        Run("project", "provision", repo.MainPath);
        settings.Current = settings.Current with
        {
            Project = spelling switch
            {
                "trailing" => repo.MainPath + Path.DirectorySeparatorChar,
                "dotdot" => Path.Combine(repo.OutsidePath, "..", "main"),
                _ => Path.GetRelativePath(Environment.CurrentDirectory, repo.MainPath),
            },
        };

        var (refused, text) = Run("project", "uninstall", repo.MainPath);

        Assert.Equal(2, refused);
        Assert.Contains("--force", text, StringComparison.Ordinal);
        Assert.True(File.Exists(InRepo(".marstown/manifest.json")));
    }

    [Theory]
    [InlineData("sibling")]
    [InlineData("inner")]
    [InlineData("empty")]
    public void Uninstall_goes_ahead_when_another_folder_or_none_is_remembered(string remembered)
    {
        Run("project", "provision", repo.MainPath);
        settings.Current = settings.Current with
        {
            Project = remembered switch
            {
                "sibling" => repo.OutsidePath,
                "inner" => Path.Combine(repo.MainPath, "specs"),
                _ => string.Empty,
            },
        };

        var (exit, _) = Run("project", "uninstall", repo.MainPath);

        Assert.Equal(0, exit);
        Assert.False(File.Exists(InRepo(".marstown/manifest.json")));
    }

    [Fact]
    public void The_cli_path_is_not_recorded_again_when_only_its_spelling_differs()
    {
        settings.Current = settings.Current with { Cli = Cli.ToUpperInvariant() + Path.DirectorySeparatorChar };
        Run("project", "provision", repo.MainPath);
        var writes = settings.Writes;

        settings.Current = settings.Current with { Cli = Cli + "x" };
        Run("project", "provision", repo.MainPath);

        Assert.Equal(0, writes);
        Assert.Equal(1, settings.Writes);
        Assert.Equal(Cli, settings.Current.Cli);
    }

    [Theory]
    [InlineData("trailing", 0)]
    [InlineData("dotdot", 0)]
    [InlineData("inner", 2)]
    public void Provisioning_takes_only_the_top_folder_of_a_repository_however_it_is_spelled(string spelling, int expected)
    {
        var folder = spelling switch
        {
            "trailing" => repo.MainPath + Path.DirectorySeparatorChar,
            "dotdot" => Path.Combine(repo.MainPath, "specs", ".."),
            _ => Path.Combine(repo.MainPath, "specs"),
        };
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "specs"));

        var (exit, text) = Run("project", "provision", folder, "--check");

        Assert.Equal(expected, exit);
        Assert.Equal(expected == 2, text.Contains("is not the top folder of its git repository", StringComparison.Ordinal));
    }
}
