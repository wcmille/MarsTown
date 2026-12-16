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

    public static IReadOnlyList<ToolDefinition> All { get; } =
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
                Root(),
                ("action", new JsonObject { ["type"] = "string", ["enum"] = Names(PermissionTable.Default.Actions.Select(a => a.Name)) }),
                ("actor", new JsonObject { ["type"] = "string", ["enum"] = Names(Actors.All.Select(a => a.Name())) }),
                ("feature", new JsonObject { ["type"] = "string", ["description"] = "the spec folder name or number, for actions on a feature" }),
                ("text", new JsonObject { ["type"] = "string", ["description"] = "the message, for say" }),
                required: ["action", "actor"])),
        new ToolDefinition(
            "sync_status",
            "sync-status",
            "Copy each spec file's status line into the store; changes made outside the game are flagged for the developer's review.",
            Schema(Root())),
    ];

    /// <summary>The definition whose subcommand is <paramref name="subcommand"/>, or null.</summary>
    public static ToolDefinition? Find(string subcommand) => All.FirstOrDefault(d => d.Subcommand == subcommand);

    /// <summary>The list in MCP tool-definition shape: <c>{"tools":[{"name","description","inputSchema"}]}</c>.</summary>
    public static JsonObject ToMcp() => new()
    {
        ["tools"] = new JsonArray([.. All.Select(d => (JsonNode)new JsonObject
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

    private static JsonObject Schema((string Name, JsonObject Type) root, (string, JsonObject) action, (string, JsonObject) actor,
        (string, JsonObject) feature, (string, JsonObject) text, string[] required) =>
        Schema([root, action, actor, feature, text], required);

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
