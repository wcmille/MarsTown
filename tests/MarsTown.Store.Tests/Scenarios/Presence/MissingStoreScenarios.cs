using System.Text.Json.Nodes;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>Edge case: the database is missing or unreadable (004 stale and missing handling).</summary>
public sealed class MissingStoreScenarios
{
    private static void AssertAsleepWithWarning(JsonObject snapshot)
    {
        Assert.Equal(["presence data missing"], snapshot["warnings"]!.AsArray().Select(w => (string)w!));
        foreach (var row in snapshot["rows"]!.AsArray())
        {
            var expected = (string?)row!["agent"] == "Picard" ? "working" : "sleeping";
            Assert.Equal(expected, (string?)row["state"]);
        }

        Assert.Equal(4, snapshot["rows"]!.AsArray().Count);
    }

    [Fact]
    public void With_no_database_every_agent_is_asleep_and_the_snapshot_says_presence_data_is_missing()
    {
        using var s = new PresenceScenario();

        AssertAsleepWithWarning(s.Snapshot());
        Assert.False(File.Exists(s.Script.Repo.DatabasePath));
    }

    [Fact]
    public void With_an_unreadable_database_every_agent_is_asleep_and_the_snapshot_says_presence_data_is_missing()
    {
        using var s = new PresenceScenario("W1");
        Directory.CreateDirectory(Path.GetDirectoryName(s.Script.Repo.DatabasePath)!);
        File.WriteAllText(s.Script.Repo.DatabasePath, "this is not a SQLite database, it is long enough to have a header page or more of text");

        AssertAsleepWithWarning(s.Snapshot());
    }

    [Fact]
    public void A_database_with_reports_gives_no_warning()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Hodor", feature: PresenceScenario.Feature004);

        Assert.Empty(s.Snapshot()["warnings"]!.AsArray());
        Assert.True(File.Exists(s.Script.Repo.DatabasePath));
    }
}
