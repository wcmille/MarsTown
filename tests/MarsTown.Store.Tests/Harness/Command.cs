using System.Text.Json.Nodes;
using MarsTown.Cli;

namespace MarsTown.Store.Tests.Harness;

/// <summary>Runs the <c>marstown</c> command in process from a directory.</summary>
public static class Command
{
    public sealed record Outcome(int Exit, string Text)
    {
        public JsonNode Json => JsonNode.Parse(Text)!;
    }

    public static Outcome Run(string directory, IClock clock, string? stdin, params string[] args)
    {
        using var input = new StringReader(stdin ?? string.Empty);
        using var output = new StringWriter();
        var exit = MarsTownCommand.Run(args, input, output, directory, clock);
        return new Outcome(exit, output.ToString());
    }

    public static Outcome Run(ScenarioScript s, string worktree, params string[] args) =>
        Run(s.Repo.PathOf(worktree), s.Clock, null, args);
}
