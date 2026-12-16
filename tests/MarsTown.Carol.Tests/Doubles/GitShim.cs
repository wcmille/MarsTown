using System.Diagnostics;
using System.Reflection;

namespace MarsTown.Carol.Tests.Doubles;

/// <summary>
/// Puts the shim <c>git.exe</c> (project MarsTown.Carol.GitShim) first on this process's PATH. The shim logs every
/// call, forwards the read-only subcommands of research R3 to the real git and refuses everything else with exit 1.
/// PATH is process-wide, so tests that install it belong to <see cref="GitShimCollection"/>, which runs alone.
/// </summary>
public sealed class GitShim : IDisposable
{
    public const string LogVariable = "MARSTOWN_GIT_SHIM_LOG";
    public const string RealGitVariable = "MARSTOWN_GIT_SHIM_REAL";

    private readonly string? oldPath;
    private readonly string folder;

    private GitShim(string shimDirectory, string realGit)
    {
        folder = Path.Combine(Path.GetTempPath(), "marstown-tests", "shim-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        LogPath = Path.Combine(folder, "calls.log");
        oldPath = Environment.GetEnvironmentVariable("PATH");
        Environment.SetEnvironmentVariable(LogVariable, LogPath);
        Environment.SetEnvironmentVariable(RealGitVariable, realGit);
        Environment.SetEnvironmentVariable("PATH", shimDirectory + Path.PathSeparator + oldPath);
    }

    public string LogPath { get; }

    /// <summary>Each call as "ok &lt;args&gt;" or "refused &lt;args&gt;", in order.</summary>
    public IReadOnlyList<string> Calls => File.Exists(LogPath) ? File.ReadAllLines(LogPath) : [];

    public IReadOnlyList<string> Refused => [.. Calls.Where(c => c.StartsWith("refused ", StringComparison.Ordinal)).Select(c => c["refused ".Length..])];

    /// <summary>Installs the shim; the real git is the one PATH finds now.</summary>
    public static GitShim Install()
    {
        var directory = typeof(GitShim).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "GitShimDirectory").Value!;
        if (!File.Exists(Path.Combine(directory, "git.exe")))
        {
            throw new InvalidOperationException($"the git shim is not built: {directory}");
        }

        return new GitShim(directory, RealGit());
    }

    /// <summary>Runs "git" as the game would, resolved through PATH; returns the exit code.</summary>
    public static int Run(string workingDirectory, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = workingDirectory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi)!;
        var stderr = process.StandardError.ReadToEndAsync();
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        _ = stderr.Result;
        return process.ExitCode;
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("PATH", oldPath);
        Environment.SetEnvironmentVariable(LogVariable, null);
        Environment.SetEnvironmentVariable(RealGitVariable, null);
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
    }

    private static string RealGit()
    {
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(dir.Trim('"'), "git.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("git.exe is not on PATH");
    }
}

/// <summary>Tests that change PATH run alone, after the parallel ones.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GitShimCollection
{
    public const string Name = "git shim";
}
