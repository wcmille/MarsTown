using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;

namespace MarsTown.Colony.Tools;

/// <summary>One of Watney's tools: its MCP name, the <c>marstown</c> subcommand it is, a description and its input schema.</summary>
public sealed record ToolDefinition(string Name, string Subcommand, string Description, JsonObject InputSchema);

/// <summary>
/// The one list both front ends use: the command dispatches on it and <c>marstown tools</c> prints it in MCP
/// tool-definition shape (research R7). No tool commits, merges or pushes (FR-016).
/// </summary>
public static class ToolDefinitions
{
    public const string QueryPrefix = "query ";

    /// <summary>The parts of the colony a <c>query</c> can name.</summary>
    public static IReadOnlyList<string> QueryParts { get; } = ["colony", "features", "agents", "places", "trash"];

    /// <summary>The tools with <see cref="PermissionTable.Default"/>'s actions; the subcommands are the same for every table.</summary>
    public static IReadOnlyList<ToolDefinition> All { get; } = For(PermissionTable.Default);

    /// <summary>The tools, the act tool naming the actions of <paramref name="table"/>, the table the command dispatches on.</summary>
    public static IReadOnlyList<ToolDefinition> For(PermissionTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return Definitions(table);
    }

    private static List<ToolDefinition> Definitions(PermissionTable table) =>
    [
        .. QueryParts.Select(part => new ToolDefinition(
            $"query_{part}",
            QueryPrefix + part,
            part == "colony"
                ? "The whole colony as JSON: features, agents, places, map objects, trash, Watney's messages, review flags and warnings. Read-only."
                : $"The colony's {part} as a JSON list. Read-only.",
            Schema(Root()))),
        new ToolDefinition(
            "act",
            "act",
            "Ask for a game action as an actor. The permission table decides; a refusal is Watney declining, with the reason, and is recorded.",
            Schema(
                [
                    Root(),
                    ("action", new JsonObject { ["type"] = "string", ["enum"] = Names(table.Actions.Select(a => a.Name)) }),
                    ("actor", new JsonObject { ["type"] = "string", ["enum"] = Names(Actors.All.Select(a => a.Name())) }),
                    ("agent", new JsonObject { ["type"] = "string", ["description"] = "the agent's name, for actor agent on the desk's actions" }),
                    ("feature", new JsonObject { ["type"] = "string", ["description"] = "the spec folder name or number, for actions on a feature" }),
                    ("text", new JsonObject { ["type"] = "string", ["description"] = "the message, for say, ask-question and answer-question" }),
                    ("question_id", new JsonObject { ["type"] = "integer", ["description"] = "the question's event id, for answer-question" }),
                    ("request_id", new JsonObject { ["type"] = "integer", ["description"] = "the merge request's event id, for approve-merge, reject-merge and defer-merge" }),
                    ("reason", new JsonObject { ["type"] = "string", ["description"] = "an optional reason, for the merge decisions" }),
                    ("confirmed", new JsonObject { ["type"] = "boolean", ["description"] = "true to carry out an action that needs confirmation; false or absent asks first" }),
                ],
                required: ["action", "actor"])),
        new ToolDefinition(
            "sync_status",
            "sync-status",
            "Copy each spec file's status line into the store; changes made outside the game are flagged for the developer's review.",
            Schema(Root())),
    ];

    /// <summary>The definition whose subcommand is <paramref name="subcommand"/>, or null.</summary>
    public static ToolDefinition? Find(string subcommand) => All.FirstOrDefault(d => d.Subcommand == subcommand);

    /// <summary>
    /// The list in MCP tool-definition shape: <c>{"tools":[{"name","description","inputSchema"}]}</c>, the act tool
    /// naming the actions of <paramref name="table"/>.
    /// </summary>
    public static JsonObject ToMcp(PermissionTable table) => new()
    {
        ["tools"] = new JsonArray([.. For(table).Select(d => (JsonNode)new JsonObject
        {
            ["name"] = d.Name,
            ["description"] = d.Description,
            ["inputSchema"] = d.InputSchema.DeepClone(),
        })]),
    };

    private static (string, JsonObject) Root() =>
        ("root", new JsonObject { ["type"] = "string", ["description"] = "the project folder; the current directory when absent" });

    private static JsonArray Names(IEnumerable<string> names) => new([.. names.Select(n => (JsonNode)n)]);

    private static JsonObject Schema(params (string Name, JsonObject Type)[] properties) => Schema(properties, required: []);

    private static JsonObject Schema((string Name, JsonObject Type)[] properties, string[] required)
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject([.. properties.Select(p => KeyValuePair.Create(p.Name, (JsonNode?)p.Type))]),
        };
        if (required.Length > 0)
        {
            schema["required"] = Names(required);
        }

        return schema;
    }
}
