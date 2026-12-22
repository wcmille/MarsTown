using System.ComponentModel;
using System.Diagnostics;

namespace MarsTown.Farm.Runners;

/// <summary>How a started program ended: its exit code, or not started, or timed out (then killed).</summary>
internal sealed record ProcessEnd(int? ExitCode, bool TimedOut, string? StartError);

/// <summary>Starts a program with arguments in a folder, discards its output, and kills it at the timeout.</summary>
internal static class ProcessRun
{
    /// <summary>How the farm starts a program: in the folder, with each argument as given, both outputs redirected, no window.</summary>
    public static ProcessStartInfo StartInfo(string program, IEnumerable<string> args, string folder)
    {
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        return start;
    }

    public static async Task<ProcessEnd> RunAsync(string program, IReadOnlyList<string> args, string folder, TimeSpan timeout, CancellationToken ct)
    {
        var start = StartInfo(program, args, folder);
        Process process;
        try
        {
            process = Process.Start(start) ?? throw new InvalidOperationException($"{program} did not start");
        }
        catch (Win32Exception e)
        {
            return new ProcessEnd(null, false, $"{program} not found: {e.Message}");
        }

        using (process)
        {
            var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(timeout);
            try
            {
                await process.WaitForExitAsync(limit.Token);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (Exception e) when (e is InvalidOperationException or Win32Exception)
                {
                    // Process already exited between WaitForExitAsync cancellation and Kill.
                }
                await process.WaitForExitAsync(CancellationToken.None);
                ct.ThrowIfCancellationRequested();
                return new ProcessEnd(null, true, null);
            }

            await Task.WhenAll(output, errors);
            return new ProcessEnd(process.ExitCode, false, null);
        }
    }
}
