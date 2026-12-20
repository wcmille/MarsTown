using MarsTown.Projects.Discovery;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>016 T013 (FR-005 amended, US6 sc.3 and sc.4, D6, D7): every git repository directly under the root, with its setup state.</summary>
public sealed class ProjectDiscoveryTests
{
    internal const string Root = @"C:\GitProjects";

    private readonly MemoryFileSystem fs = new();

    public ProjectDiscoveryTests() => fs.AddDirectory(Root);

    /// <summary>A repository folder: <c>.git</c> as a folder, with <c>specs/</c>, the manifest and the database as asked.</summary>
    internal static void Repo(MemoryFileSystem fs, string name, bool specs = true, bool manifest = false, bool database = false)
    {
        var folder = Path.Combine(Root, name);
        fs.AddFile(Path.Combine(folder, ".git", "HEAD"), "ref: refs/heads/main\n");
        if (specs)
        {
            fs.AddDirectory(Path.Combine(folder, "specs"));
        }

        if (manifest)
        {
            fs.AddFile(Path.Combine(folder, ".marstown", "manifest.json"), "{\"version\":1,\"items\":[]}");
        }

        if (database)
        {
            fs.AddFile(Path.Combine(folder, ".git", "marstown", "colony.db"), "db");
        }
    }

    private DiscoveryResult Discover() => ProjectDiscovery.Discover(Root, fs);

    [Fact]
    public void Every_repository_is_listed_with_its_setup_state_and_a_plain_folder_is_not()
    {
        Repo(fs, "Ready", manifest: true, database: true);
        Repo(fs, "NoStore", manifest: true);
        Repo(fs, "NoManifest", database: true);
        Repo(fs, "Bare", specs: false);
        fs.AddDirectory(Path.Combine(Root, "Plain", "specs"));

        var result = Discover();

        Assert.Null(result.Problem);
        Assert.Equal(
            [("Bare", ProjectSetup.NoSpecs), ("NoManifest", ProjectSetup.NeedsSetup), ("NoStore", ProjectSetup.NeedsSetup), ("Ready", ProjectSetup.Ready)],
            result.Projects.Select(p => (p.Name, p.Setup)));
        Assert.Equal(Path.Combine(Root, "Ready"), result.Projects[3].Path);
        Assert.All(result.Projects, p => Assert.False(p.IsWorktree));
    }

    [Fact]
    public void Projects_are_sorted_by_name_ignoring_case_and_ties_are_stable_by_ordinal()
    {
        foreach (var name in new[] { "beta", "Alpha", "alpha2", "Gamma", "delta" })
        {
            Repo(fs, name);
        }

        Assert.Equal(["Alpha", "alpha2", "beta", "delta", "Gamma"], Discover().Projects.Select(p => p.Name));
    }

    [Fact]
    public void A_linked_worktree_is_listed_and_finds_its_database_in_the_common_git_folder()
    {
        Repo(fs, "Main", manifest: true, database: true);
        var tree = Path.Combine(Root, "Main-wt");
        fs.AddFile(Path.Combine(tree, ".git"), @"gitdir: C:\GitProjects\Main\.git\worktrees\Main-wt" + "\n");
        fs.AddDirectory(Path.Combine(tree, "specs"));
        fs.AddFile(Path.Combine(tree, ".marstown", "manifest.json"), "{}");

        var worktree = Assert.Single(Discover().Projects, p => p.Name == "Main-wt");

        Assert.True(worktree.IsWorktree);
        Assert.Equal(ProjectSetup.Ready, worktree.Setup);
    }

    [Fact]
    public void A_git_file_without_gitdir_is_not_a_repository()
    {
        var folder = Path.Combine(Root, "Odd");
        fs.AddFile(Path.Combine(folder, ".git"), "not a pointer\n");
        fs.AddDirectory(Path.Combine(folder, "specs"));

        Assert.Empty(Discover().Projects);
    }

    [Fact]
    public void Dot_folders_and_reparse_points_are_skipped()
    {
        Repo(fs, ".hidden");
        Repo(fs, "Linked");
        Repo(fs, "Kept");
        fs.ReparsePoints.Add(Path.Combine(Root, "Linked"));

        Assert.Equal(["Kept"], Discover().Projects.Select(p => p.Name));
    }

    [Fact]
    public void A_nested_project_is_not_listed_and_neither_is_its_plain_parent()
    {
        var nested = Path.Combine(Root, "a", "b");
        fs.AddFile(Path.Combine(nested, ".git", "HEAD"), "ref\n");
        fs.AddDirectory(Path.Combine(nested, "specs"));

        Assert.Empty(Discover().Projects);
    }

    [Fact]
    public void A_folder_with_specs_and_no_git_is_not_listed()
    {
        fs.AddDirectory(Path.Combine(Root, "NoGit", "specs"));

        Assert.Empty(Discover().Projects);
    }

    [Fact]
    public void A_repository_shaped_like_Starcross_with_specs_and_no_store_needs_setup()
    {
        Repo(fs, "Starcross");
        fs.AddFile(Path.Combine(Root, "Starcross", ".claude", "agents", "picard.md"), "own");
        fs.AddFile(Path.Combine(Root, "Starcross", "docs", "Characters.md"), "own");

        var project = Assert.Single(Discover().Projects);

        Assert.Equal(ProjectSetup.NeedsSetup, project.Setup);
    }

    [Fact]
    public void A_missing_root_gives_RootMissing_and_no_projects()
    {
        var result = ProjectDiscovery.Discover(@"C:\Nowhere", fs);

        Assert.Equal(DiscoveryProblem.RootMissing, result.Problem);
        Assert.Empty(result.Projects);
    }

    [Fact]
    public void A_root_that_cannot_be_listed_gives_RootUnreadable_and_no_exception()
    {
        Repo(fs, "Alpha");
        fs.FailWhen = (op, _) => op == "list";

        var result = Discover();

        Assert.Equal(DiscoveryProblem.RootUnreadable, result.Problem);
        Assert.Empty(result.Projects);
    }

    [Fact]
    public void A_child_that_throws_on_inspection_is_skipped()
    {
        Repo(fs, "Alpha");
        Repo(fs, "Broken");
        fs.FailWhen = (op, path) => op == "attributes" && path.EndsWith("Broken", StringComparison.Ordinal);

        Assert.Equal(["Alpha"], Discover().Projects.Select(p => p.Name));
    }

    [Fact]
    public void Discovery_reads_no_file_but_a_git_pointer_and_writes_nothing()
    {
        Repo(fs, "Alpha", manifest: true, database: true);
        fs.AddFile(Path.Combine(Root, "Alpha", "specs", "001", "spec.md"), "x");
        fs.AddFile(Path.Combine(Root, "Tree", ".git"), @"gitdir: C:\GitProjects\Alpha\.git\worktrees\Tree");

        Discover();

        Assert.Empty(fs.Changed);
        Assert.Equal([Path.Combine(Root, "Tree", ".git")], fs.Log.Where(e => e.Op == "read").Select(e => e.Path));
    }

    [Fact]
    public void Check_accepts_a_project_path_with_a_trailing_separator()
    {
        Repo(fs, "Alpha", manifest: true, database: true);

        var candidate = ProjectDiscovery.Check(Root, Path.Combine(Root, "Alpha") + Path.DirectorySeparatorChar, fs);

        Assert.NotNull(candidate);
        Assert.Equal("Alpha", candidate.Name);
        Assert.Equal(Path.Combine(Root, "Alpha"), candidate.Path);
    }
}
