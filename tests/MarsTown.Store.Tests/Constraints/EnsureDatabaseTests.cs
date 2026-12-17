using System.Diagnostics;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>016 T018 (FR-017, Edge Cases locked): the store creates its database without writing an event.</summary>
public sealed class EnsureDatabaseTests : IDisposable
{
    private readonly TempStore s = new();

    public void Dispose() => s.Dispose();

    [Fact]
    public void A_fresh_repository_gets_the_database_at_the_current_schema_and_no_event()
    {
        Assert.Equal(DatabaseSchema.Missing, s.Store().SchemaOnDisk());

        s.Store().EnsureDatabase();

        Assert.True(File.Exists(s.Repository.DatabasePath));
        using (var db = s.OpenDatabase())
        {
            Assert.Equal(2L, DirectSql.Scalar(db, "PRAGMA user_version;"));
            Assert.Equal(0L, DirectSql.Scalar(db, "SELECT count(*) FROM events;"));
        }

        Assert.Equal(DatabaseSchema.Current, s.Store().SchemaOnDisk());
    }

    [Fact]
    public void A_second_call_changes_nothing()
    {
        s.Store().EnsureDatabase();
        var path = s.Repository.DatabasePath;
        var bytes = File.ReadAllBytes(path);
        var time = File.GetLastWriteTimeUtc(path);

        s.Store().EnsureDatabase();

        Assert.Equal(bytes, File.ReadAllBytes(path));
        Assert.Equal(time, File.GetLastWriteTimeUtc(path));
    }

    [Fact]
    public void A_database_at_an_older_schema_is_migrated_and_keeps_its_events()
    {
        CreateVersion1Store();
        Assert.Equal(DatabaseSchema.Older, s.Store().SchemaOnDisk());

        s.Store().EnsureDatabase();

        using var db = s.OpenDatabase();
        Assert.Equal(2L, DirectSql.Scalar(db, "PRAGMA user_version;"));
        Assert.Equal(1L, DirectSql.Scalar(db, "SELECT count(*) FROM events;"));
    }

    [Fact]
    public void A_locked_database_gives_a_store_exception_within_the_busy_timeout()
    {
        CreateVersion1Store();
        using var holder = s.OpenDatabase();
        DirectSql.Execute(holder, "BEGIN IMMEDIATE;");
        var clock = Stopwatch.StartNew();

        Assert.Throws<StoreException>(() => new ColonyStore(s.Repository, s.Clock) { BusyTimeout = TimeSpan.FromSeconds(1) }.EnsureDatabase());

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), $"took {clock.Elapsed}");
    }

    private void CreateVersion1Store()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(s.Repository.DatabasePath)!);
        using var stream = typeof(EnsureDatabaseTests).Assembly.GetManifestResourceStream("Fixtures.schema-v1.sql")!;
        using var reader = new StreamReader(stream);
        using var db = s.OpenDatabase();
        DirectSql.Execute(db, "PRAGMA journal_mode = WAL;");
        DirectSql.Execute(db, reader.ReadToEnd());
        DirectSql.Insert(db, s.WorktreePath, "b1", Reports.Make(agent: "Hodor", message: "one"));
    }
}
