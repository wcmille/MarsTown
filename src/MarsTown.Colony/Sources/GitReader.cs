using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MarsTown.Colony.Sources;

/// <summary>Reads the opened folder's git state by running <c>git</c>; never writes.</summary>
public static class GitReader
{
    public static GitState Read(string folder)
    {
        var inside = Run(folder, "rev-parse", "--is-inside-work-tree");
        return new GitState(inside is { ExitCode: 0, Output: "true" });
    }

    /// <summary>Runs git in <paramref name="folder"/>; a git that cannot start counts as a failed call.</summary>
    internal static (int ExitCode, string Output) Run(string folder, params string[] args)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                return (-1, string.Empty);
            }

            var stderr = process.StandardError.ReadToEndAsync();
            var stdout = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            _ = stderr.Result;
            return (process.ExitCode, stdout.Trim());
        }
        catch (Win32Exception)
        {
            return (-1, string.Empty);
        }
    }
}
