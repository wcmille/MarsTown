using System.Diagnostics;

namespace MarsTown.Store.Tests.Harness;

/// <summary>
/// A real git repository in a temp folder: a main worktree on branch <c>main</c> with one empty commit,
/// further worktrees added with <c>git worktree add</c>, and a folder outside any repository.
/// </summary>
public sealed class FixtureRepo : IDisposable
{
    public const string Detached = "(detached)";

    private readonly Dictionary<string, string> worktrees = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> branches = new(StringComparer.Ordinal);

    public FixtureRepo()
    {
        Root = Path.Combine(Path.GetTempPath(), "marstown-tests", Guid.NewGuid().ToString("N"));
        MainPath = Path.Combine(Root, "main");
        OutsidePath = Path.Combine(Root, "outside");
        Directory.CreateDirectory(MainPath);
        Directory.CreateDirectory(OutsidePath);
        Git(MainPath, "init", "-q", "-b", "main");
        Git(MainPath, "-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "--allow-empty", "-m", "init");
        worktrees["main"] = MainPath;
        branches["main"] = "main";
    }

    public string Root { get; }

    public string MainPath { get; }

    /// <summary>A folder that is not inside any git repository.</summary>
    public string OutsidePath { get; }

    /// <summary>The git common directory, found independently of the code under test.</summary>
    public string CommonDir => Path.Combine(MainPath, ".git");

    public string DatabasePath => Path.Combine(CommonDir, "marstown", "colony.db");

    public string PathOf(string worktree) => worktrees[worktree];

    public string BranchOf(string worktree) => branches[worktree];

    public IReadOnlyDictionary<string, string> Worktrees => worktrees;

    /// <summary>Adds worktree <paramref name="name"/> on a new branch.</summary>
    public string AddWorktree(string name, string branch)
    {
        var path = Path.Combine(Root, name);
        Git(MainPath, "worktree", "add", "-q", "-b", branch, path);
        worktrees[name] = path;
        branches[name] = branch;
        return path;
    }

    /// <summary>Adds worktree <paramref name="name"/> with a detached HEAD.</summary>
    public string AddDetachedWorktree(string name)
    {
        var path = Path.Combine(Root, name);
        Git(MainPath, "worktree", "add", "-q", "--detach", path);
        worktrees[name] = path;
        branches[name] = Detached;
        return path;
    }

    public void RemoveWorktree(string name)
    {
        Git(MainPath, "worktree", "remove", "--force", worktrees[name]);
        worktrees.Remove(name);
    }

    public static string Git(string workingDirectory, params string[] args)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("git did not start");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"git {string.Join(' ', args)} failed: {stderr}");
        }

        return stdout.Result.Trim();
    }

    public void Dispose()
    {
        if (!Directory.Exists(Root))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A file still held by another process; the temp folder is cleaned later.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }
}
