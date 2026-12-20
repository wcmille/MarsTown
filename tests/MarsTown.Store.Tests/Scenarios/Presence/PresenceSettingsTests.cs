using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>Expiry from settings.expiry_minutes, walking time from the optional settings.walk_seconds (research R4).</summary>
public sealed class PresenceSettingsTests
{
    [Fact]
    public void Defaults_are_30_minutes_and_10_seconds_when_there_is_no_database_yet()
    {
        using var s = new PresenceScenario();

        Assert.Equal(new PresenceSettings(TimeSpan.FromMinutes(30), TimeSpan.FromSeconds(10)), PresenceSettings.Read(s.Script.Store("main")));
        Assert.False(File.Exists(s.Script.Repo.DatabasePath));
    }

    [Fact]
    public void The_store_expiry_is_read_and_walk_seconds_defaults_to_10_when_absent()
    {
        using var s = new PresenceScenario();
        s.Report("main", "Hodor");
        using (var db = s.Script.OpenDatabase())
        {
            DirectSql.Execute(db, "UPDATE settings SET value = '45' WHERE key = 'expiry_minutes';");
        }

        Assert.Equal(new PresenceSettings(TimeSpan.FromMinutes(45), TimeSpan.FromSeconds(10)), PresenceSettings.Read(s.Script.Store("main")));
    }

    [Fact]
    public void A_walk_seconds_row_sets_the_walking_time()
    {
        using var s = new PresenceScenario();
        s.Report("main", "Hodor");
        using (var db = s.Script.OpenDatabase())
        {
            DirectSql.Execute(db, "INSERT INTO settings (key, value) VALUES ('walk_seconds', '2.5');");
        }

        Assert.Equal(new PresenceSettings(TimeSpan.FromMinutes(30), TimeSpan.FromSeconds(2.5)), PresenceSettings.Read(s.Script.Store("main")));
    }

    [Theory]
    [InlineData("walk_seconds", "soon")]
    [InlineData("walk_seconds", "-1")]
    [InlineData("expiry_minutes", "0")]
    [InlineData("expiry_minutes", "1e300")]
    [InlineData("walk_seconds", "1e300")]
    public void A_setting_that_is_not_a_usable_number_is_an_error_naming_it(string key, string value)
    {
        using var s = new PresenceScenario();
        s.Report("main", "Hodor");
        using (var db = s.Script.OpenDatabase())
        {
            DirectSql.Execute(db, $"INSERT OR REPLACE INTO settings (key, value) VALUES ('{key}', '{value}');");
        }

        var error = Assert.Throws<StoreException>(() => PresenceSettings.Read(s.Script.Store("main")));
        Assert.Contains($"settings.{key}", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("15")]
    [InlineData("soon")]
    public void US7_a_sleep_minutes_row_has_no_effect_on_the_read_window(string value)
    {
        // Spec 005 FR-020 amended 2026-12-16: the sleeper window is withdrawn; reports are read from twice the expiry
        // plus the walk before now (research R3), whatever settings.sleep_minutes says.
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: PresenceScenario.Feature004);
        using (var db = s.Script.OpenDatabase())
        {
            DirectSql.Execute(db, $"INSERT INTO settings (key, value) VALUES ('sleep_minutes', '{value}');");
        }

        for (var i = 0; i < 4; i++)
        {
            s.Clock.Advance(TimeSpan.FromMinutes(25));
            s.Report("W1", "Hodor", kind: "progress", feature: PresenceScenario.Feature004);
        }

        s.Clock.Advance(TimeSpan.FromMinutes(20));

        // Now 12:00: reports from 10:59:50 on are read, so the stint is known from 11:15.
        Assert.Equal("2026-12-16T11:15:00.000Z", (string?)s.Row("Hodor")["since"]);
    }

    [Fact]
    public void Reading_the_settings_writes_nothing()
    {
        using var s = new PresenceScenario();
        s.Report("main", "Hodor");
        var before = File.GetLastWriteTimeUtc(s.Script.Repo.DatabasePath);
        var events = s.Script.EventCount();

        PresenceSettings.Read(s.Script.Store("main"));

        Assert.Equal(events, s.Script.EventCount());
        using var db = s.Script.OpenDatabase();
        Assert.Equal(1L, DirectSql.Scalar(db, "SELECT count(*) FROM settings;"));
        Assert.Equal(before, File.GetLastWriteTimeUtc(s.Script.Repo.DatabasePath));
    }
}
