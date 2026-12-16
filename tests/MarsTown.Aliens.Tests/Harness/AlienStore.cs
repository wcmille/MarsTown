using System.Text.Json.Nodes;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Aliens.Tests.Harness;

/// <summary>
/// A real colony store in a temp folder with no git repository: the folder stands in for the common directory, and
/// worktrees "W1" (branch b1) and "W2" (branch b2) report into it. Reports go through the store's own validation.
/// </summary>
public sealed class AlienStore : IDisposable
{
    public AlienStore()
    {
        Root = Path.Combine(Path.GetTempPath(), "marstown-tests", "aliens-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public TestClock Clock { get; } = new();

    public RepositoryInfo Worktree(string name = "W1") =>
        new(Root, Path.Combine(Root, name), name == "W1" ? "b1" : "b2");

    public ColonyStore Store(string worktree = "W1") => new(Worktree(worktree), Clock);

    /// <summary>Stores <paramref name="report"/> from <paramref name="worktree"/> and returns its event id; fails the test when rejected.</summary>
    public long Report(JsonObject report, string worktree = "W1")
    {
        Clock.Advance(TimeSpan.FromSeconds(1));
        return Store(worktree).Report(report.ToJsonString()) switch
        {
            ReportStored stored => stored.EventId,
            ReportRejected rejected => throw new InvalidOperationException("rejected: " + string.Join("; ", rejected.Reasons.Select(r => $"{r.Field}: {r.Message}"))),
            _ => throw new InvalidOperationException("unknown result"),
        };
    }

    /// <summary>The store's answer to <paramref name="report"/>, without failing the test.</summary>
    public ReportResult TryReport(JsonObject report, string worktree = "W1") => Store(worktree).Report(report.ToJsonString());

    /// <summary>Writes a row under a template version this library does not know, as a newer tool would.</summary>
    public void InsertNewerVersionRow(string kind)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Worktree().DatabasePath, Pooling = false }.ToString());
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO template_versions (version) VALUES (3);
            INSERT INTO events (recorded_at, worktree_path, branch, template_version, actor, agent, kind, report)
            VALUES ('2026-12-16T11:00:00.000Z', $wt, 'b1', 3, 'agent', 'Floyd', $kind, $report);
            """;
        command.Parameters.AddWithValue("$wt", Worktree().WorktreePath);
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$report", $$"""{"template_version":3,"actor":"agent","agent":"Floyd","kind":"{{kind}}"}""");
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }
}
