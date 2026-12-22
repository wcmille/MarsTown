using System.Diagnostics;
using System.Text;

namespace MarsTown.Projects.Tests.Harness;

/// <summary>Runs Windows PowerShell 5.1 (<c>powershell -NoProfile</c>) as an agent would, with its own standard input and environment.</summary>
public static class PowerShell
{
    public sealed record Result(int ExitCode, string Output, string Error, int ProcessId);

    public static Result Run(string workingDirectory, string? stdin, Dictionary<string, string?>? environment, params string[] args)
    {
        var start = new ProcessStartInfo("powershell")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        foreach (var (name, value) in environment ?? [])
        {
            start.Environment[name] = value;
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("powershell did not start");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (stdin is not null)
        {
            process.StandardInput.Write(stdin);
        }

        process.StandardInput.Close();
        if (!process.WaitForExit(TimeSpan.FromSeconds(120)))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("powershell did not finish in 120 s");
        }

        return new Result(process.ExitCode, output.Result, error.Result, process.Id);
    }
}
