using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Constraints.TemplateV2;

/// <summary>A store written by the version 1 tool is migrated to schema 2 with every event byte-for-byte kept.</summary>
public sealed class MigrationTests
{
    [Fact]
    public void A_version_1_store_is_migrated_on_the_next_report_and_keeps_every_event()
    {
        using var s = new ScenarioScript("W1");
        CreateVersion1Store(s);
        var before = DirectSql.Snapshot(s.OpenDatabase);

        var stored = s.Report("W1", Reports.Make(agent: "Floyd", kind: "progress", version: 2));

        Assert.Equal(4L, (long?)stored["event_id"]);
        using var db = s.OpenDatabase();
        Assert.Equal(2L, DirectSql.Scalar(db, "PRAGMA user_version;"));
        Assert.Equal("1,2", DirectSql.Scalar(db, "SELECT group_concat(version) FROM (SELECT version FROM template_versions ORDER BY version);"));
        Assert.Contains("'resolved'", (string)DirectSql.Scalar(db, "SELECT sql FROM sqlite_master WHERE type = 'table' AND name = 'events';")!, StringComparison.Ordinal);
        Assert.StartsWith(before + "\n", DirectSql.Snapshot(s.OpenDatabase), StringComparison.Ordinal);
        Assert.Equal(0L, DirectSql.Scalar(db, "SELECT count(*) FROM sqlite_master WHERE name LIKE 'events_v1%';"));
    }

    [Fact]
    public void A_version_1_store_is_read_by_the_new_tool_without_losing_rows()
    {
        using var s = new ScenarioScript("W1");
        CreateVersion1Store(s);

        var now = s.Query("main", q => q.AgentsNow())["rows"]!.AsArray();

        Assert.Equal(new[] { "Hodor", "Wright" }, now.Select(r => (string)r!["agent"]!));
    }

    [Fact]
    public void The_rules_still_hold_after_migration()
    {
        using var s = new ScenarioScript("W1");
        CreateVersion1Store(s);
        s.Report("W1", Reports.Make(version: 2));
        using var db = s.OpenDatabase();

        Assert.Throws<SqliteException>(() => DirectSql.Execute(db, "DELETE FROM events;"));
        var error = Assert.Throws<SqliteException>(() => DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(kind: "dance")));
        Assert.Contains("kind: unknown kind 'dance'", error.Message, StringComparison.Ordinal);
    }

    /// <summary>Three events written by the version 1 schema, exactly as the version 1 tool created it.</summary>
    private static void CreateVersion1Store(ScenarioScript s)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(s.Repo.DatabasePath)!);
        using var stream = typeof(MigrationTests).Assembly.GetManifestResourceStream("Fixtures.schema-v1.sql")!;
        using var reader = new StreamReader(stream);
        var schema = reader.ReadToEnd();
        using var db = s.OpenDatabase();
        DirectSql.Execute(db, "PRAGMA journal_mode = WAL;");
        DirectSql.Execute(db, schema);
        DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(agent: "Hodor", feature: "002-colony-store", message: "one"));
        DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(agent: "Wright", kind: "progress", placeType: "farm", detailJson: """{"x":[1,{"y":null}]}"""));
        DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(agent: "Hodor", kind: "done", feature: "002-colony-store"));
    }
}
