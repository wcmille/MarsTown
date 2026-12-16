using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>Events are append-only (FR-007, SC-005, research R4).</summary>
public sealed class AppendOnlyTests
{
    [Theory]
    [InlineData("UPDATE events SET message = 'changed' WHERE id = 1;")]
    [InlineData("UPDATE events SET agent = 'Floyd';")]
    [InlineData("DELETE FROM events WHERE id = 1;")]
    [InlineData("DELETE FROM events;")]
    [InlineData("INSERT INTO events (id, worktree_path, branch, template_version, actor, agent, kind, report) VALUES (1, 'x', 'b', 1, 'agent', 'Hodor', 'done', '{\"template_version\":1,\"actor\":\"agent\",\"agent\":\"Hodor\",\"kind\":\"done\"}') ON CONFLICT (id) DO UPDATE SET kind = 'done';")]
    public void Updates_and_deletes_abort_and_leave_every_event_as_it_was(string sql)
    {
        using var s = Scripted();
        var before = Snapshot(s);
        using var db = s.OpenDatabase();

        var error = Assert.Throws<SqliteException>(() => DirectSql.Execute(db, sql));

        Assert.Contains("events are append-only", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, Snapshot(s));
    }

    [Fact]
    public void Insert_or_replace_cannot_overwrite_an_event()
    {
        using var s = Scripted();
        var before = Snapshot(s);
        using var db = s.OpenDatabase();
        const string report = """{"template_version":1,"actor":"agent","agent":"Hodor","kind":"done"}""";

        var error = Assert.Throws<SqliteException>(() => DirectSql.Execute(db, $"""
            INSERT OR REPLACE INTO events (id, worktree_path, branch, template_version, actor, agent, kind, report)
            VALUES (1, 'x', 'b', 1, 'agent', 'Hodor', 'done', '{report}');
            """));

        Assert.Contains("id: an event id is set by the store and must be new", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, Snapshot(s));
    }

    [Fact]
    public void An_explicit_id_below_the_latest_is_refused_so_ids_keep_the_recorded_order()
    {
        using var s = Scripted();
        using var db = s.OpenDatabase();
        DirectSql.Execute(db, "SELECT 1;");
        var latest = (long)DirectSql.Scalar(db, "SELECT max(id) FROM events;")!;

        var error = Assert.Throws<SqliteException>(() => DirectSql.Execute(db, """
            INSERT INTO events (id, worktree_path, branch, template_version, actor, agent, kind, report)
            VALUES (0, 'x', 'b', 1, 'agent', 'Hodor', 'done', '{"template_version":1,"actor":"agent","agent":"Hodor","kind":"done"}');
            """));

        Assert.Contains("id: an event id is set by the store and must be new", error.Message, StringComparison.Ordinal);
        Assert.Equal(latest, (long)DirectSql.Scalar(db, "SELECT max(id) FROM events;")!);
    }

    [Fact]
    public void After_a_scripted_sequence_earlier_events_are_byte_for_byte_the_same()
    {
        using var s = new ScenarioScript("W1", "W2");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: "002-colony-store", message: "first", detailJson: """{"a":[1,2,{"b":null}]}"""));
        s.Report("W2", Reports.Make(agent: "Floyd", kind: "bug_found", placeType: "farm"));
        var before = Snapshot(s);

        s.Clock.Advance(TimeSpan.FromHours(2));
        s.Report("W1", Reports.Make(agent: "Hodor", kind: "done", feature: "002-colony-store"));
        s.Report("W1", "not JSON");
        s.Report("W2", Reports.Make(kind: "dance"));
        s.Query("W2", q => q.AgentsNow());
        s.Query("W2", q => q.OnFeature("002-colony-store"));
        s.Query("W2", q => q.SpecStatus(null));
        using (var db = s.OpenDatabase())
        {
            Assert.ThrowsAny<SqliteException>(() => DirectSql.Execute(db, "UPDATE events SET message = 'x';"));
            DirectSql.Insert(db, s.Repo.PathOf("W2"), "b2", Reports.Make(agent: "Belle"));
        }

        var after = Snapshot(s);
        Assert.StartsWith(before, after, StringComparison.Ordinal);
        Assert.Equal(4, after.Split('\n').Length);
    }

    [Fact]
    public void A_deleted_worktree_keeps_its_events()
    {
        using var s = new ScenarioScript("W1", "W2");
        s.Report("W1", Reports.Make(agent: "Hodor", message: "from W1"));
        var path = s.Repo.PathOf("W1");

        s.Repo.RemoveWorktree("W1");

        Assert.False(Directory.Exists(path));
        var rows = s.Store("W2").History(new HistoryFilter { Worktree = path }).Rows;
        Assert.Equal("from W1", (string?)Assert.Single(rows)["message"]);
    }

    private static ScenarioScript Scripted()
    {
        var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: "002-colony-store", message: "one"));
        s.Report("W1", Reports.Make(agent: "Hodor", kind: "progress", feature: "002-colony-store", message: "two"));
        return s;
    }

    /// <summary>Every column of every event, as hex of its stored bytes and its storage type, one line per event.</summary>
    private static string Snapshot(ScenarioScript s)
    {
        using var db = s.OpenDatabase();
        return (string)DirectSql.Scalar(db, """
            SELECT group_concat(line, char(10)) FROM (
              SELECT id || ':' || hex(recorded_at) || ':' || hex(worktree_path) || ':' || hex(branch) || ':'
                     || typeof(template_version) || template_version || ':' || hex(actor) || ':' || hex(agent) || ':' || hex(kind) || ':'
                     || typeof(feature) || hex(feature) || ':' || typeof(place_type) || hex(place_type) || ':'
                     || typeof(message) || hex(message) || ':' || typeof(detail) || hex(detail) || ':' || hex(report) AS line
                FROM events ORDER BY id);
            """)!;
    }
}
