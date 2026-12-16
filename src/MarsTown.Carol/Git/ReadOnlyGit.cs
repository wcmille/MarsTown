using MarsTown.Colony.Sources;

namespace MarsTown.Carol.Git;

/// <summary>
/// The only way Carol's library runs git: through 003's <see cref="GitReader"/>, and only the read subcommands of
/// research R3 (FR-008). Anything else throws before a process starts.
/// </summary>
internal static class ReadOnlyGit
{
    public static (int ExitCode, string Output) Run(string folder, params string[] args)
    {
        if (!IsRead(args))
        {
            throw new InvalidOperationException($"not a read-only git call: git {string.Join(' ', args)}");
        }

        return GitReader.Run(folder, args);
    }

    /// <summary>True for <c>worktree list</c>, <c>branch --merged|--show-current</c>, and the read-only subcommands.</summary>
    public static bool IsRead(IReadOnlyList<string> args) => args switch
    {
        ["for-each-ref" or "merge-base" or "status" or "log" or "rev-parse", ..] => true,
        ["worktree", "list", ..] => true,
        ["branch", "--merged" or "--show-current", ..] => true,
        _ => false,
    };

    public static List<string> Lines(string output) =>
        [.. output.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0)];
}
