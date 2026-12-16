using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Harness;

/// <summary>
/// A scenario: a fixture repository, a test clock, and steps run from a named worktree
/// (report, query, set the clock, direct SQL). Expected JSON may name worktrees as "{W1}".
/// </summary>
public sealed class ScenarioScript : IDisposable
{
    public ScenarioScript(params string[] worktrees)
    {
        foreach (var name in worktrees)
        {
            Repo.AddWorktree(name, "b" + name.TrimStart('W'));
        }
    }

    public FixtureRepo Repo { get; } = new();

    public TestClock Clock { get; } = new();

    /// <summary>The repository as the fixture knows it, independent of <see cref="RepositoryLocator"/>.</summary>
    public RepositoryInfo RepositoryAt(string worktree) =>
        new(Repo.CommonDir, Repo.PathOf(worktree), Repo.BranchOf(worktree));

    public ColonyStore Store(string worktree) => new(RepositoryAt(worktree), Clock);

    public JsonObject Report(string worktree, string reportJson) => Store(worktree).Report(reportJson).ToJson();

    public JsonObject Query(string worktree, Func<ColonyStore, QueryResult> query) => query(Store(worktree)).ToJson();

    public JsonObject History(string worktree = "main") => Query(worktree, s => s.History(new HistoryFilter()));

    public int EventCount() => History()["rows"]!.AsArray().Count;

    /// <summary>Replaces each "{name}" (quotes included) with the worktree path as a JSON string.</summary>
    public string Expand(string template)
    {
        foreach (var (name, path) in Repo.Worktrees)
        {
            template = template.Replace($"\"{{{name}}}\"", JsonSerializer.Serialize(path), StringComparison.Ordinal);
        }

        return template;
    }

    public void Expect(string expectedTemplate, JsonNode? actual) => JsonAssert.Equal(Expand(expectedTemplate), actual);

    /// <summary>A direct connection to the colony database, as an agent without the command would use.</summary>
    public SqliteConnection OpenDatabase()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Repo.DatabasePath,
            Pooling = false,
        }.ToString());
        connection.Open();
        return connection;
    }

    public void Dispose() => Repo.Dispose();
}

/// <summary>Builds report JSON in template version 1.</summary>
public static class Reports
{
    public static string Make(
        string agent = "Hodor",
        string kind = "started",
        string? feature = null,
        string? placeType = null,
        string? message = null,
        string actor = "agent",
        int version = 1,
        string? detailJson = null)
    {
        var report = new JsonObject
        {
            ["template_version"] = version,
            ["actor"] = actor,
            ["agent"] = agent,
            ["kind"] = kind,
        };
        if (feature is not null)
        {
            report["feature"] = feature;
        }

        if (placeType is not null)
        {
            report["place_type"] = placeType;
        }

        if (message is not null)
        {
            report["message"] = message;
        }

        if (detailJson is not null)
        {
            report["detail"] = JsonNode.Parse(detailJson);
        }

        return report.ToJsonString();
    }
}
