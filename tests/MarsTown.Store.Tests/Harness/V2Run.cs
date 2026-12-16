using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Harness;

/// <summary>Runs a version 2 case through the command path (validator) or a direct insert (trigger).</summary>
public static class V2Run
{
    /// <summary>A store in W1 holding one event (id 1).</summary>
    public static ScenarioScript StoreWithOneEvent()
    {
        var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "First", message: "event 1"));
        return s;
    }

    public static void RejectedByValidator(string name, string report, string field, string message)
    {
        using var s = StoreWithOneEvent();

        var result = s.Report("W1", report);

        Assert.True((string?)result["status"] == "rejected", $"{name}: got {result.ToJsonString()}");
        var first = result["reasons"]![0]!;
        Assert.True(field == (string?)first["field"] && message == (string?)first["message"], $"{name}: got {first.ToJsonString()}");
        Assert.Equal(1, s.EventCount());
    }

    public static void RejectedByTrigger(string name, string report, string field, string message)
    {
        using var s = StoreWithOneEvent();
        using var db = s.OpenDatabase();

        var error = Assert.Throws<SqliteException>(() => DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", report));

        Assert.True(error.Message.Contains($"'{field}: {message}'", StringComparison.Ordinal), $"{name}: got {error.Message}");
        Assert.Equal(1, s.EventCount());
    }

    public static void AcceptedByBoth(string name, string report)
    {
        using var s = StoreWithOneEvent();

        var result = s.Report("W1", report);
        using (var db = s.OpenDatabase())
        {
            DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", report);
        }

        Assert.True((string?)result["status"] == "stored", $"{name}: got {result.ToJsonString()}");
        Assert.Equal(3, s.EventCount());
    }
}
