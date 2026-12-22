using MarsTown.Farm.Runners;
using MarsTown.Store;

namespace MarsTown.Farm.Adapters;

/// <summary>
/// The real <see cref="IGitHead"/> of a folder (009 US6, D14). It only reads: <c>rev-parse HEAD</c> and
/// <c>status --porcelain</c>. Null when the folder is not a repository or git cannot start.
/// </summary>
public sealed class FolderGitHead(string folder, IGitProcess git) : IGitHead
{
    public FolderGitHead(string folder)
        : this(folder, GitProcess.Shared)
    {
    }

    public string Folder { get; } = folder;

    public GitHead? Read()
    {
        if (Run("rev-parse", "HEAD") is not { ExitCode: 0, Output: var commit } || commit.Length == 0)
        {
            return null;
        }

        return Run("status", "--porcelain") is { ExitCode: 0, Output: var changes } ? new GitHead(commit, changes.Length == 0) : null;
    }

    private (int ExitCode, string Output)? Run(params string[] args) =>
        git.Run(Folder, args) is { Started: true } result ? (result.ExitCode, result.Output.Trim()) : null;
}
