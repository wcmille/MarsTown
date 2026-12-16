using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>
/// A temporary project folder for a scenario: a real git repository (<see cref="FixtureRepo"/>) or, when
/// <c>git</c> is false, a plain folder outside any repository.
/// </summary>
public sealed class ColonyFixture : IDisposable
{
    public const string FixtureAuthor = "fixture";
    private const string MainWorktree = "main";

    public ColonyFixture(bool git)
    {
        Repo = new FixtureRepo();
        IsGit = git;
        Folder = git ? Repo.MainPath : Repo.OutsidePath;
    }

    /// <summary>The folder the colony is opened on.</summary>
    public string Folder { get; }

    public bool IsGit { get; }

    public FixtureRepo Repo { get; }

    /// <summary>The path of worktree <paramref name="worktree"/>; <c>main</c> or null is the opened folder.</summary>
    public string PathOf(string? worktree) =>
        worktree is null or MainWorktree ? Folder : Repo.PathOf(worktree);

    public void WriteFile(string relativePath, string text, string? worktree = null)
    {
        var path = Path.Combine(PathOf(worktree), relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public void Commit(string message, string? worktree = null, string? author = null)
    {
        RequireGit("commit");
        var path = PathOf(worktree);
        var name = author ?? FixtureAuthor;
        FixtureRepo.Git(path, "add", "-A");
        FixtureRepo.Git(path, "-c", $"user.name={name}", "-c", "user.email=fixture@example.invalid", "commit", "-q", "--allow-empty", "-m", message);
    }

    public void AddWorktree(string name, string branch)
    {
        RequireGit("add-worktree");
        Repo.AddWorktree(name, branch);
    }

    public void AddBranch(string name, string? from = null)
    {
        RequireGit("add-branch");
        if (from is null)
        {
            FixtureRepo.Git(Folder, "branch", name);
        }
        else
        {
            FixtureRepo.Git(Folder, "branch", name, from);
        }
    }

    /// <summary>Removes worktree <paramref name="name"/> with git; its branch stays.</summary>
    public void RemoveWorktree(string name)
    {
        RequireGit("remove-worktree");
        Repo.RemoveWorktree(name);
    }

    /// <summary>Deletes worktree <paramref name="name"/>'s folder behind git's back, so git sees it as prunable.</summary>
    public void DeleteWorktreeFolder(string name)
    {
        var path = PathOf(name);
        foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(path, recursive: true);
    }

    /// <summary>Merges <paramref name="branch"/> into the opened folder's branch with a merge commit.</summary>
    public void Merge(string branch)
    {
        RequireGit("merge");
        FixtureRepo.Git(Folder, "-c", $"user.name={FixtureAuthor}", "-c", "user.email=fixture@example.invalid", "merge", "-q", "--no-ff", "-m", $"merge {branch}", branch);
    }

    public void RenameBranch(string from, string to)
    {
        RequireGit("rename-branch");
        FixtureRepo.Git(Folder, "branch", "-m", from, to);
    }

    public void Dispose() => Repo.Dispose();

    private void RequireGit(string step)
    {
        if (!IsGit)
        {
            throw new InvalidOperationException($"step '{step}' needs a git fixture");
        }
    }
}
