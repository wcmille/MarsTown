using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Cli;

/// <summary>
/// The <c>marstown</c> command: one JSON document out on standard output (contracts/marstown-cli.md).
/// Exit codes: 0 stored or answered, 1 report rejected, 2 tool error.
/// </summary>
public static class MarsTownCommand
{
    public const int Ok = 0;
    public const int Rejected = 1;
    public const int Error = 2;

    public static int Run(IReadOnlyList<string> args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock)
    {
        try
        {
            if (args.Count == 0)
            {
                throw new StoreException("missing subcommand; use 'marstown report' or 'marstown query'");
            }

            var rest = args.Skip(1);
            return args[0] switch
            {
                "report" => Report(rest, stdin, stdout, currentDirectory, clock),
                "query" => Query(rest, stdout, currentDirectory, clock),
                _ => throw new StoreException($"unknown subcommand '{args[0]}'; use 'marstown report' or 'marstown query'"),
            };
        }
        catch (StoreException e)
        {
            Write(stdout, new JsonObject { ["status"] = "error", ["message"] = e.Message });
            return Error;
        }
    }

    private static int Report(IEnumerable<string> args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock)
    {
        var options = Options.Parse(args, valueOptions: ["--json"], flagOptions: []);
        var report = options.Value("--json") ?? stdin.ReadToEnd();
        var store = new ColonyStore(RepositoryLocator.Locate(currentDirectory), clock);
        var result = store.Report(report);
        Write(stdout, result.ToJson());
        return result is ReportStored ? Ok : Rejected;
    }

    private static readonly string[] Selectors = ["--on-feature", "--in-worktree", "--view", "--history"];

    private static readonly string[] HistoryFilters =
        ["--agent", "--worktree", "--branch", "--feature", "--place-type", "--since", "--until"];

    private static int Query(IEnumerable<string> args, TextWriter stdout, string currentDirectory, IClock clock)
    {
        var options = Options.Parse(args, valueOptions: ["--on-feature", "--in-worktree", "--view", "--status", .. HistoryFilters], flagOptions: ["--history"]);
        var chosen = Selectors.Where(options.Has).ToList();
        switch (chosen.Count)
        {
            case 0:
                throw new StoreException("query needs one of --on-feature, --in-worktree, --view or --history");
            case > 1:
                throw new StoreException("query takes only one of --on-feature, --in-worktree, --view or --history");
        }

        var selector = chosen[0];
        if (selector != "--history" && HistoryFilters.FirstOrDefault(options.Has) is { } filter)
        {
            throw new StoreException($"'{filter}' applies only to --history");
        }

        var store = new ColonyStore(RepositoryLocator.Locate(currentDirectory), clock);
        var result = selector switch
        {
            "--on-feature" => store.OnFeature(options.Value(selector)!),
            "--in-worktree" => store.InWorktree(options.Value(selector)!),
            _ => throw new StoreException($"{selector} is not built yet"),
        };
        Write(stdout, result.ToJson());
        return Ok;
    }

    private static void Write(TextWriter stdout, JsonNode json) => stdout.WriteLine(json.ToJsonString());
}
