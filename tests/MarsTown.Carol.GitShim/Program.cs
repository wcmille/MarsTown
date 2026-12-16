using System.Diagnostics;

// The shim git of 010's NoGitWriteTests. It appends "ok <args>" or "refused <args>" to the file named by
// MARSTOWN_GIT_SHIM_LOG, forwards read-only calls to the git named by MARSTOWN_GIT_SHIM_REAL and refuses the rest.
// Its read list is written here on purpose, apart from the library's, so the two are checked against each other.
var line = string.Join(' ', args);
var read = args switch
{
    ["for-each-ref" or "merge-base" or "status" or "log" or "rev-parse", ..] => true,
    ["worktree", "list", ..] => true,
    ["branch", "--merged" or "--show-current", ..] => true,

    // The store's RepositoryLocator (002) reads the current branch this way; with a second ref it would write.
    ["symbolic-ref", "--short", "-q", "HEAD"] => true,
    _ => false,
};

var log = Environment.GetEnvironmentVariable("MARSTOWN_GIT_SHIM_LOG");
if (log is not null)
{
    File.AppendAllLines(log, [(read ? "ok " : "refused ") + line]);
}

if (!read)
{
    Console.Error.WriteLine($"git shim: refused a call that is not read-only: git {line}");
    return 1;
}

var psi = new ProcessStartInfo(Environment.GetEnvironmentVariable("MARSTOWN_GIT_SHIM_REAL") ?? "git")
{
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    UseShellExecute = false,
};
foreach (var arg in args)
{
    psi.ArgumentList.Add(arg);
}

using var process = Process.Start(psi)!;
using var stdout = Console.OpenStandardOutput();
using var stderr = Console.OpenStandardError();
var errors = process.StandardError.BaseStream.CopyToAsync(stderr);
process.StandardOutput.BaseStream.CopyTo(stdout);
process.WaitForExit();
errors.Wait();
return process.ExitCode;
