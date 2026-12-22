using MarsTown.Colony.Permissions;
using MarsTown.Colony.Tools;

namespace MarsTown.Cli;

/// <summary>The help of feature 003's subcommands, built from the tool definitions and the permission table (SC-006).</summary>
internal static class ColonyHelp
{
    public static string Text { get; } = Build();

    private static string Build()
    {
        var subcommands = string.Join('\n', ToolDefinitions.All.Select(d => $"  marstown {d.Subcommand,-16}  {d.Description}"));
        var actions = string.Join('\n', Composition.ComposedFolder.PermissionTableOf().Actions.Select(a =>
            $"  `{a.Name}` ({string.Join(", ", a.Allowed.Select(actor => actor.Name()))}){(a.OwnedBy is { } owner && owner != "feature 6" ? $": unavailable, defined by {owner}" : string.Empty)}"));
        return $$"""
            The colony (options --root <folder> for another project folder, --pretty for indented JSON):
            {{subcommands}}
              marstown tools             Watney's tools in MCP tool-definition shape, from the same list.
            act input (--json or standard input): {"action":"...","actor":"commander|watney|agent","feature":"...","text":"..."}
              desk actions (feature 6) also take "agent" (an agent's name), "question_id", "request_id", "reason" and "confirmed" (true after the confirmation question).
            Exit 1 when the action is refused: Watney declines with the reason, and the refusal is recorded.
            Actions and the actors allowed:
            {{actions}}
            """;
    }
}
