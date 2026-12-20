namespace MarsTown.Docs.Cli;

/// <summary>
/// The docs-mirror command line (contracts/cli.md): <c>generate|check [--docs &lt;folder&gt;]</c>.
/// Exit 0 pass, 1 check failed, 2 usage error, missing docs folder or I/O error.
/// </summary>
public static class CommandLine
{
    public const int Passed = 0;
    public const int CheckFailed = 1;
    public const int UsageOrIoError = 2;

    private const string Usage = "usage: docs-mirror generate|check [--docs <folder>]";

    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        if (args.Count == 0)
        {
            return Fail(error, Usage);
        }

        if (args[0] is not ("generate" or "check"))
        {
            return Fail(error, $"docs-mirror: unknown command '{args[0]}'; {Usage}");
        }

        var (docs, problem) = DocsFolderArgument(args);
        if (problem is not null)
        {
            return Fail(error, $"docs-mirror: {problem}; {Usage}");
        }

        if (!Directory.Exists(docs))
        {
            return Fail(error, $"docs-mirror: docs folder not found: {docs}");
        }

        try
        {
            return args[0] == "generate" ? Generate(docs, output) : Check(docs, output);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Fail(error, $"docs-mirror: {e.Message}");
        }
    }

    private static (string Docs, string? Problem) DocsFolderArgument(IReadOnlyList<string> args)
    {
        var docs = "docs";
        var seenDocs = false;
        for (var i = 1; i < args.Count; i++)
        {
            if (args[i] != "--docs")
            {
                return (docs, $"unknown option '{args[i]}'");
            }

            if (seenDocs)
            {
                return (docs, "--docs is given twice");
            }

            seenDocs = true;
            if (++i >= args.Count)
            {
                return (docs, "--docs needs a folder");
            }

            docs = args[i];
        }

        if (string.IsNullOrWhiteSpace(docs))
        {
            return (docs, "--docs needs a folder");
        }

        try
        {
            return (Path.GetFullPath(docs), null);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException)
        {
            return (docs, $"invalid docs folder: {e.Message}");
        }
    }

    private static int Generate(string docs, TextWriter output)
    {
        WriteLines(output, new MirrorGenerator().Generate(docs).Lines);
        return Passed;
    }

    private static int Check(string docs, TextWriter output)
    {
        var result = new MirrorChecker().Check(docs);
        WriteLines(output, result.Lines);
        return result.Passed ? Passed : CheckFailed;
    }

    private static void WriteLines(TextWriter output, IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            output.WriteLine(line);
        }
    }

    private static int Fail(TextWriter error, string message)
    {
        error.WriteLine(message);
        return UsageOrIoError;
    }
}
