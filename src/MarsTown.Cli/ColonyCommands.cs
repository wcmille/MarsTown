using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Colony.Tools;
using MarsTown.Desk;
using MarsTown.Store;

namespace MarsTown.Cli;

/// <summary>
/// Feature 003's subcommands (specs/003-colony-model/contracts/marstown-cli.md), dispatched on
/// <see cref="ToolDefinitions"/>: <c>query colony|features|agents|places|trash</c>, <c>act</c>, <c>sync-status</c>
/// and <c>tools</c>.
/// </summary>
internal static class ColonyCommands
{
    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>True when <paramref name="args"/> (after <c>query</c>) name a part of the colony rather than a store query.</summary>
    public static bool IsColonyQuery(IReadOnlyList<string> args) =>
        args.Count > 0 && ToolDefinitions.Find(ToolDefinitions.QueryPrefix + args[0]) is not null;

    public static int Query(IReadOnlyList<string> args, TextWriter stdout, string currentDirectory, IClock clock)
    {
        var part = args[0];
        var options = Options.Parse(args.Skip(1), valueOptions: ["--root"], flagOptions: ["--pretty"]);
        var root = options.Value("--root") ?? currentDirectory;
        var colony = JsonNode.Parse(ColonyJson.Write(ColonyOpener.Open(root, ReaderAt(root, clock))))!.AsObject();
        var answer = new JsonObject { ["status"] = "ok", ["query"] = part, [part] = part == "colony" ? colony : colony[part]!.DeepClone() };
        Write(stdout, answer, options.Has("--pretty"));
        return MarsTownCommand.Ok;
    }

    public static int Act(IEnumerable<string> args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock)
    {
        var options = Options.Parse(args, valueOptions: ["--json", "--root"], flagOptions: ["--pretty"]);
        var root = options.Value("--root") ?? currentDirectory;
        var input = options.Value("--json") ?? stdin.ReadToEnd().TrimStart('﻿');
        var request = RequestOf(input);
        var store = new ColonyStore(RepositoryLocator.Locate(root), clock);
        var table = Table();
        var service = new ActionService(table, root, new StoreReader(store), new StoreWriter(store), clock)
        {
            Handlers = DeskActHandlers.For(new DeskActions(root, store, table, clock)),
        };
        var result = service.Act(request);
        Write(stdout, result.ToJson(), options.Has("--pretty"));
        return result.Status is ActionResult.Refused or DeskResult.Rejected ? MarsTownCommand.Rejected : MarsTownCommand.Ok;
    }

    public static int SyncStatus(IEnumerable<string> args, TextWriter stdout, string currentDirectory, IClock clock)
    {
        var options = Options.Parse(args, valueOptions: ["--root"], flagOptions: ["--pretty"]);
        var root = options.Value("--root") ?? currentDirectory;
        if (!Directory.Exists(Path.Combine(root, "specs")))
        {
            throw new NoSpecsException(root);
        }

        var store = new ColonyStore(RepositoryLocator.Locate(root), clock);
        var result = new StatusSync(root, new StoreReader(store), new StoreWriter(store), clock).Run();
        Write(stdout, result.ToJson(), options.Has("--pretty"));
        return MarsTownCommand.Ok;
    }

    public static int Tools(IEnumerable<string> args, TextWriter stdout)
    {
        var options = Options.Parse(args, valueOptions: [], flagOptions: ["--pretty"]);
        Write(stdout, ToolDefinitions.ToMcp(Table()), options.Has("--pretty"));
        return MarsTownCommand.Ok;
    }

    /// <summary>The store of the folder's repository, or null outside a repository (the colony is then smaller, FR-019).</summary>
    private static StoreReader? ReaderAt(string root, IClock clock)
    {
        try
        {
            return new StoreReader(new ColonyStore(RepositoryLocator.Locate(root), clock));
        }
        catch (RepositoryNotFoundException)
        {
            return null;
        }
    }

    private static ActionRequest RequestOf(string input)
    {
        JsonObject json;
        try
        {
            json = JsonNode.Parse(input) as JsonObject ?? throw new ActionInputException("act input must be a JSON object");
        }
        catch (JsonException e)
        {
            throw new ActionInputException($"act input is not valid JSON: {e.Message}");
        }

        string? Text(string key) => json[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
        return new ActionRequest(
            Text("action") ?? throw new ActionInputException("act input needs 'action'"),
            Text("actor") ?? throw new ActionInputException("act input needs 'actor'"),
            Text("feature"),
            Text("text"),
            json);
    }

    /// <summary>003's table with the desk's rows (feature 6), as <c>act</c> and the help use it.</summary>
    public static PermissionTable Table() => DeskPermissions.Register(PermissionTable.Default);

    private static void Write(TextWriter stdout, JsonNode json, bool pretty) =>
        stdout.WriteLine(json.ToJsonString(pretty ? Pretty : Compact).Replace("\r\n", "\n", StringComparison.Ordinal));
}
