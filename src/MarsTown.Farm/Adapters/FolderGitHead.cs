using System.ComponentModel;
using System.Diagnostics;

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
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = Folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(start);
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
