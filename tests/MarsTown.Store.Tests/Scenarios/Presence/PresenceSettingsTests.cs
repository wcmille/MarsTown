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

    [Fact]
    public void US7_sleep_minutes_is_60_when_absent()
    {
        using var s = new PresenceScenario();
        using var noDatabase = new PresenceScenario();
        s.Report("main", "Hodor");

        Assert.Equal(60, PresenceSettings.Read(s.Script.Store("main")).SleepMinutes);
        Assert.Equal(60, PresenceSettings.Read(noDatabase.Script.Store("main")).SleepMinutes);
    }

    [Theory]
    [InlineData("15", 15)]
    [InlineData("soon", 60)]
    [InlineData("0", 60)]
    [InlineData("-5", 60)]
    public void US7_a_sleep_minutes_row_sets_the_sleeper_window_and_an_unusable_one_gives_60(string value, double minutes)
    {
        using var s = new PresenceScenario();
        s.Report("main", "Hodor");
        using (var db = s.Script.OpenDatabase())
        {
            DirectSql.Execute(db, $"INSERT INTO settings (key, value) VALUES ('sleep_minutes', '{value}');");
        }

        Assert.Equal(minutes, PresenceSettings.Read(s.Script.Store("main")).SleepMinutes);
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
