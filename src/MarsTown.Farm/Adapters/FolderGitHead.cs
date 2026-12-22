using System.ComponentModel;
using System.Diagnostics;
using MarsTown.Farm.Runners;

namespace MarsTown.Farm.Adapters;

/// <summary>
/// The real <see cref="IGitHead"/> of a folder (009 US6, D14). It only reads: <c>rev-parse HEAD</c> and
/// <c>status --porcelain</c>. Null when the folder is not a repository or the tool cannot run.
/// </summary>
public sealed class FolderGitHead(string folder) : IGitHead
{
    public string Folder { get; } = folder;

    public GitHead? Read()
    {
        if (Run("rev-parse", "HEAD") is not { ExitCode: 0, Output: var commit } || commit.Length == 0)
        {
            return null;
        }

        return Run("status", "--porcelain") is { ExitCode: 0, Output: var changes } ? new GitHead(commit, changes.Length == 0) : null;
    }

    private (int ExitCode, string Output)? Run(params string[] args)
    {
        try
        {
            using var process = Process.Start(ProcessRun.StartInfo("git", args, Folder));
            if (process is null)
            {
                return null;
            }

            var errors = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            _ = errors.Result;
            return (process.ExitCode, output.Trim());
        }
        catch (Win32Exception)
        {
            return null;
        }
    }
}
