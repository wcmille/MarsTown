using System.Globalization;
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

    private const string KnownSubcommands = "known subcommands: report, query, act, sync-status, tools, project";

    public static int Run(IReadOnlyList<string> args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock) =>
        Run(args, stdin, stdout, currentDirectory, clock, null);

    /// <summary>As <see cref="Run(IReadOnlyList{string}, TextReader, TextWriter, string, IClock)"/>, with the environment of <c>project</c> (null: this machine's).</summary>
    public static int Run(IReadOnlyList<string> args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock, ProjectEnvironment? project)
    {
        if (args.Contains("--help") || args.Contains("-h"))
        {
            stdout.WriteLine(HelpText.Text);
            return Ok;
        }

        try
        {
            if (args.Count == 0)
            {
                throw new StoreException($"missing subcommand; {KnownSubcommands}");
            }

            var rest = args.Skip(1);
            return args[0] switch
            {
                "report" => Report(rest, stdin, stdout, currentDirectory, clock),
                "query" when ColonyCommands.IsColonyQuery([.. rest]) => ColonyCommands.Query([.. rest], stdout, currentDirectory, clock),
                "query" => Query(rest, stdout, currentDirectory, clock),
                "act" => ColonyCommands.Act(rest, stdin, stdout, currentDirectory, clock),
                "sync-status" => ColonyCommands.SyncStatus(rest, stdout, currentDirectory, clock),
                "tools" => ColonyCommands.Tools(rest, stdout),
                "project" => ProjectCommand.Run([.. rest], stdin, stdout, currentDirectory, clock, project ?? ProjectEnvironment.ForMachine(clock)),
                _ => throw new StoreException($"unknown subcommand '{args[0]}'; {KnownSubcommands}"),
            };
        }
        catch (Exception e) when (e is StoreException or Colony.NoSpecsException or Colony.Permissions.ActionInputException)
        {
            stdout.WriteLine(ErrorJson(e.Message));
            return Error;
        }
    }

    private static int Report(IEnumerable<string> args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock)
    {
        var options = Options.Parse(args, valueOptions: ["--json"], flagOptions: []);
        // Windows PowerShell 5.1 pipes a UTF-8 byte-order mark before the text.
        var report = options.Value("--json") ?? stdin.ReadToEnd().TrimStart('﻿');
        var store = new ColonyStore(RepositoryLocator.Locate(currentDirectory), clock);
        var result = store.Report(report);
        Write(stdout, result.ToJson());
        return result is ReportStored ? Ok : Rejected;
    }

    private static readonly string[] Selectors = ["--on-feature", "--in-worktree", "--view", "--history"];

    private static readonly string[] HistoryFilters =
        ["--agent", "--worktree", "--branch", "--feature", "--place-type", "--kind", "--since", "--until"];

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
        if (selector != "--history" && HistoryFilters.FirstOrDefault(options.Has) is { } misplaced)
        {
            throw new StoreException($"'{misplaced}' applies only to --history");
        }

        var view = options.Value("--view");
        if (options.Has("--status") && view != "spec-status")
        {
            throw new StoreException("'--status' applies only to --view spec-status");
        }

        if (view is not null && !Views.ContainsKey(view))
        {
            throw new StoreException($"unknown view '{view}'; views: {string.Join(", ", Views.Keys)}");
        }

        var history = selector == "--history" ? HistoryFilterOf(options) : null;
        var store = new ColonyStore(RepositoryLocator.Locate(currentDirectory), clock);
        var result = selector switch
        {
            "--on-feature" => store.OnFeature(options.Value(selector)!),
            "--in-worktree" => store.InWorktree(options.Value(selector)!),
            "--history" => store.History(history!),
            _ => Views[view!](store, options),
        };
        Write(stdout, result.ToJson());
        return Ok;
    }

    /// <summary>The views of <c>--view</c>, in the order the help and the error message list them.</summary>
    private static readonly OrderedDictionary<string, Func<ColonyStore, Options, QueryResult>> Views = new()
    {
        ["agents-now"] = (store, _) => store.AgentsNow(),
        ["on-feature"] = (store, _) => store.OnFeature(null),
        ["in-worktree"] = (store, _) => store.InWorktree(null),
        ["spec-status"] = (store, options) => store.SpecStatus(options.Value("--status")),
        ["open-questions"] = (store, _) => store.OpenQuestions(),
        ["pending-decisions"] = (store, _) => store.PendingDecisions(),
        ["decisions"] = (store, _) => store.Decisions(),
        ["pending-actions"] = (store, _) => store.PendingActions(),
        ["subject-state"] = (store, _) => store.SubjectState(),
    };

    private static HistoryFilter HistoryFilterOf(Options options) => new()
    {
        Agent = options.Value("--agent"),
        Worktree = options.Value("--worktree"),
        Branch = options.Value("--branch"),
        Feature = options.Value("--feature"),
        PlaceType = options.Value("--place-type"),
        Kind = Kind(options.Value("--kind")),
        Since = Time(options, "--since"),
        Until = Time(options, "--until"),
    };

    private static string? Kind(string? kind) =>
        kind is null || ReportTemplate.Kinds.Contains(kind)
            ? kind
            : throw new StoreException($"unknown kind '{kind}'; allowed kinds: {string.Join(", ", ReportTemplate.Kinds)}");

    private static DateTimeOffset? Time(Options options, string name)
    {
        var text = options.Value(name);
        if (text is null)
        {
            return null;
        }

        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
            ? time
            : throw new StoreException($"'{name}' is not a valid time: '{text}'");
    }

    /// <summary>The error document, compact: <c>{"status":"error","message":...}</c>.</summary>
    internal static string ErrorJson(string message) => new JsonObject { ["status"] = "error", ["message"] = message }.ToJsonString();

    private static void Write(TextWriter stdout, JsonNode json) => stdout.WriteLine(json.ToJsonString());
}
