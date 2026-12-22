using MarsTown.Store.Tests.Harness;
using MarsTown.Store.Tests.Scenarios.Presence;

namespace MarsTown.Store.Tests.Bva;

/// <summary>Research R4: a setting that is not a usable number is an error naming it, never a crash.</summary>
public sealed class PresenceExpiryRangeTests
{
    // Boundary: the largest expiry the store itself accepts. 002's on-feature query takes any expiry_minutes below
    // the minutes since 0001-01-01 (about 1.06e9), so 999999999 answers "on it" there. Presence reads from twice
    // the expiry plus the walk before now, which falls before DateTimeOffset.MinValue and throws.
    [Fact]
    public void A_snapshot_with_an_expiry_the_store_accepts_does_not_throw()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: PresenceScenario.Feature004);
        using (var db = s.Script.OpenDatabase())
        {
            DirectSql.Execute(db, "UPDATE settings SET value = '999999999' WHERE key = 'expiry_minutes';");
        }

        Assert.Equal("on it", s.Script.Store("main").OnFeature(PresenceScenario.Feature004).Answer);

        var error = Record.Exception(() => s.Calculator().Snapshot());

        Assert.Null(error);
    }
}
