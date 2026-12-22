using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MarsTown.Store;

/// <summary>How one git command ended: its exit code and standard output as git wrote it, or, when git did not start, why.</summary>
public sealed record GitOutput(int ExitCode, string Output, Exception? StartError = null)
{
    /// <summary>Whether git started; when it did not, <see cref="ExitCode"/> is -1 and <see cref="Output"/> is empty.</summary>
    public bool Started => StartError is null;
}

/// <summary>Runs one read-only git command in a directory. Callers take it as a dependency so tests can fake git.</summary>
public interface IGitProcess
{
    GitOutput Run(string directory, params string[] args);
}

/// <summary>
/// The one place the product starts git: in the directory, each argument as given, both outputs redirected in UTF-8 and
/// no window. A git that cannot start (not on the PATH, or a directory that does not exist) is a result, not an exception.
/// </summary>
public sealed class GitProcess : IGitProcess
{
    private GitProcess()
    {
    }

    public static IGitProcess Shared { get; } = new GitProcess();

    public GitOutput Run(string directory, params string[] args)
    {
        try
        {
            using var process = Process.Start(StartInfo(directory, args));
            if (process is null)
            {
                return new GitOutput(-1, string.Empty, new InvalidOperationException("git could not be started"));
            }

            var error = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            _ = error.Result;
            return new GitOutput(process.ExitCode, output);
        }
        catch (Win32Exception e)
        {
            return new GitOutput(-1, string.Empty, e);
        }
    }

    internal static ProcessStartInfo StartInfo(string directory, IEnumerable<string> args)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        return start;
    }
}
