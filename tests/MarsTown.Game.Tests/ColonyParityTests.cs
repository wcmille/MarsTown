using System.Text.Json.Nodes;
using MarsTown.Cli;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests;

/// <summary>
/// The command line's <c>query colony</c> answers with the colony the game derives for the same folder: presence (005 P5),
/// the aliens (009), the findings (014) and the desk (006) included, so an agent reading the colony sees what the map shows.
/// </summary>
public sealed class ColonyParityTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public ColonyParityTests()
    {
        Write(repo.MainPath, "specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        Write(repo.MainPath, ".claude/agents/hodor.md", "---\nname: hodor\n---\n\nWorkplace: construction site\n");
        Write(repo.MainPath, ".claude/agents/scrooge.md", "---\nname: scrooge\n---\n\nWorkplace: audit office\n");
    }

    public void Dispose() => repo.Dispose();

    private static void Write(string folder, string path, string text)
    {
        var full = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private void Report(string json)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock).Report(json));
    }

    private JsonNode Cli(string folder)
    {
        using var output = new StringWriter();
        Assert.Equal(0, MarsTownCommand.Run(["query", "colony", "--root", folder], new StringReader(string.Empty), output, repo.Root, clock));
        return JsonNode.Parse(output.ToString())!["colony"]!;
    }

    private JsonNode Game(string folder) => JsonNode.Parse(new FolderSource(folder, clock).Colony().Colony)!;

    [Fact]
    public void The_command_lines_colony_is_the_colony_the_game_derives_for_the_folder()
    {
        Report("""{"template_version":2,"actor":"agent","agent":"Hodor","kind":"started","feature":"001-a"}""");
        Report("""{"template_version":2,"actor":"agent","agent":"Scrooge","kind":"started"}""");
        Report("""{"template_version":2,"actor":"agent","agent":"Scrooge","kind":"finding","detail":{"id":"S1","title":"a status is stale"}}""");
        Report("""{"template_version":2,"actor":"agent","agent":"Floyd","kind":"bug_found","detail":{"count":1,"bugs":[{"id":"B1","description":"a bug"}]}}""");

        var game = Game(repo.MainPath);
        var cli = Cli(repo.MainPath);

        Assert.True(JsonNode.DeepEquals(game, cli), $"game:\n{game.ToJsonString()}\ncli:\n{cli.ToJsonString()}");
        Assert.All(new[] { "presence_at", "aliens", "desk" }, key => Assert.NotNull(cli[key]));
    }

    [Fact]
    public void Outside_a_repository_both_answer_with_the_desk_and_no_store_sections()
    {
        Write(repo.OutsidePath, "specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");

        var game = Game(repo.OutsidePath);
        var cli = Cli(repo.OutsidePath);

        Assert.True(JsonNode.DeepEquals(game, cli), $"game:\n{game.ToJsonString()}\ncli:\n{cli.ToJsonString()}");
        Assert.NotNull(cli["desk"]);
        Assert.Null(cli["presence_at"]);
    }
}
