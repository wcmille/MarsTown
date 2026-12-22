using System.Text.Json.Nodes;
using MarsTown.Farm.Days;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Floyd;

/// <summary>The latest new day is read newest first and the read stops once it is found (perf D5), counted by the store.</summary>
public sealed class LatestNewDayBoundedReadTests : IDisposable
{
    private readonly TempStore temp = new();

    public LatestNewDayBoundedReadTests() => temp.Store().EnsureDatabase();

    public void Dispose() => temp.Dispose();

    /// <summary>Writes farm progress reports by the game in one transaction, straight into the events table, to keep the test fast.</summary>
    private void Insert(IEnumerable<string> events)
    {
        using var db = temp.OpenDatabase();
        DirectSql.Execute(db, "BEGIN;");
        var sol = 0;
        foreach (var e in events)
        {
            sol++;
            var report = new JsonObject
            {
                ["template_version"] = 2,
                ["actor"] = "commander",
                ["agent"] = "MarsTown",
                ["kind"] = "progress",
                ["place_type"] = StoreGameEvents.PlaceType,
                ["message"] = $"Sol {sol}.",
                ["detail"] = new JsonObject { ["event"] = e, ["sol"] = sol },
            };
            DirectSql.Insert(db, temp.WorktreePath, "b1", report.ToJsonString());
        }

        DirectSql.Execute(db, "COMMIT;");
    }

    [Fact]
    public void The_latest_new_day_reads_one_row_when_it_is_the_latest_farm_event()
    {
        Insert([.. Enumerable.Repeat(GameEvent.NewDayOk, 29), GameEvent.NewDayFailed]);
        var store = temp.Store();

        var latest = new StoreGameEvents(store).LatestNewDay();

        Assert.Equal(new GameEvent(GameEvent.NewDayFailed, 30, null, "Sol 30."), latest);
        Assert.Equal(1, store.RowsRead);
    }

    [Fact]
    public void Newer_farm_events_that_are_not_a_new_day_are_read_past()
    {
        Insert([.. Enumerable.Repeat(GameEvent.NewDayOk, 20), GameEvent.NewDayFailed, "watered", "weeded", "pruned"]);

        Assert.Equal(new GameEvent(GameEvent.NewDayFailed, 21, null, "Sol 21."), new StoreGameEvents(temp.Store()).LatestNewDay());
    }
}
