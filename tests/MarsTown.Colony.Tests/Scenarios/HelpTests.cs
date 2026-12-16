using System.Text.Json.Nodes;
using MarsTown.Cli;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Tools;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T037, SC-006: the help and the tool list name every subcommand and every action.</summary>
public sealed class HelpTests
{
    private static string Run(params string[] args)
    {
        using var output = new StringWriter();
        MarsTownCommand.Run(args, new StringReader(string.Empty), output, Directory.GetCurrentDirectory(), new TestClock());
        return output.ToString();
    }

    [Fact]
    public void Help_names_every_subcommand_and_every_action_with_its_actors()
    {
        var help = Run("--help");

        Assert.All(ToolDefinitions.All, d => Assert.Contains($"marstown {d.Subcommand}", help));
        Assert.All(PermissionTable.Default.Actions, a => Assert.Contains(
            $"`{a.Name}` ({string.Join(", ", a.Allowed.Select(actor => actor.Name()))})", help));
        Assert.Contains("marstown tools", help);
    }

    [Fact]
    public void The_tool_list_names_every_action_in_the_act_schema()
    {
        var act = JsonNode.Parse(Run("tools"))!["tools"]!.AsArray().Single(t => t!["name"]!.GetValue<string>() == "act")!;

        Assert.Equal(
            PermissionTable.Default.Actions.Select(a => a.Name),
            act["inputSchema"]!["properties"]!["action"]!["enum"]!.AsArray().Select(n => n!.GetValue<string>()));
    }
}
