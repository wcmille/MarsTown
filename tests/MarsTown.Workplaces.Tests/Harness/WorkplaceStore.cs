using System.Text.Json.Nodes;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Workplaces.Tests.Harness;

/// <summary>
/// A real colony store in a temp folder with no git repository (as the Aliens tests use): the folder stands in for
/// the common directory and worktree "W1" (branch b1) reports into it, through the store's own validation.
/// </summary>
public sealed class WorkplaceStore : IDisposable
{
    public WorkplaceStore()
    {
        Root = Path.Combine(Path.GetTempPath(), "marstown-tests", "workplaces-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public TestClock Clock { get; } = new();

    public RepositoryInfo Worktree => new(Root, Path.Combine(Root, "W1"), "b1");

    public ColonyStore Store => new(Worktree, Clock);

    /// <summary>Stores <paramref name="report"/> one second after the last and returns its event id; fails the test when rejected.</summary>
    public long Report(JsonObject report)
    {
        Clock.Advance(TimeSpan.FromSeconds(1));
        return Store.Report(report.ToJsonString()) switch
        {
            ReportStored stored => stored.EventId,
            ReportRejected rejected => throw new InvalidOperationException("rejected: " + string.Join("; ", rejected.Reasons.Select(r => $"{r.Field}: {r.Message}"))),
            _ => throw new InvalidOperationException("unknown result"),
        };
    }

    /// <summary>The time the store recorded for event <paramref name="eventId"/>.</summary>
    public string RecordedAt(long eventId) =>
        Store.History(new HistoryFilter()).Rows.Single(r => r["event_id"]!.GetValue<long>() == eventId)["recorded_at"]!.GetValue<string>();

    /// <summary>Writes a row under a template version this library does not know, as a newer tool would.</summary>
    public void InsertNewerVersionRow(string kind, string detailJson)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Worktree.DatabasePath, Pooling = false }.ToString());
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO template_versions (version) VALUES (3);
            INSERT INTO events (recorded_at, worktree_path, branch, template_version, actor, agent, kind, detail, report)
            VALUES ('2026-12-16T11:00:00.000Z', $wt, 'b1', 3, 'agent', 'Xavier', $kind, $detail, $report);
            """;
        command.Parameters.AddWithValue("$wt", Worktree.WorktreePath);
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$detail", detailJson);
        command.Parameters.AddWithValue("$report", $$"""{"template_version":3,"actor":"agent","agent":"Xavier","kind":"{{kind}}","detail":{{detailJson}}}""");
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

/// <summary>The template v2 reports this feature reads (docs/colony-report-template.md).</summary>
public static class Reports
{
    public static JsonObject Suggestion(string id, string title, string agent = "Xavier") =>
        Make(agent, "suggestion", new JsonObject { ["id"] = id, ["title"] = title });

    public static JsonObject Finding(string id, string title, bool? needsDecision = null, string agent = "Scrooge", string? feature = null)
    {
        var detail = new JsonObject { ["id"] = id, ["title"] = title };
        if (needsDecision is { } needs)
        {
            detail["needs_decision"] = needs;
        }

        var report = Make(agent, "finding", detail);
        if (feature is not null)
        {
            report["feature"] = feature;
        }

        return report;
    }

    /// <summary>A <c>resolved</c> naming <paramref name="reference"/> for <paramref name="agent"/>'s item, by any actor.</summary>
    public static JsonObject Resolved(string reference, string agent = "Xavier", string actor = "agent")
    {
        var report = Make(agent, "resolved", new JsonObject { ["ref"] = reference });
        report["actor"] = actor;
        return report;
    }

    public static JsonObject Started(string agent) => new()
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = agent,
        ["kind"] = "started",
    };

    private static JsonObject Make(string agent, string kind, JsonObject detail) => new()
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = agent,
        ["kind"] = kind,
        ["detail"] = detail,
    };
}
