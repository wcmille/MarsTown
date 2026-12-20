using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Floyd;

public sealed class OnThisQueryExpiryTests
{
    [Theory]
    [InlineData("Infinity")]
    [InlineData("1e20")]
    [InlineData("10000000000")]
    public void Out_of_range_or_non_finite_expiry_minutes_throws_StoreException(string value)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: "002-colony-store"));
        using (var db = s.OpenDatabase())
        {
            DirectSql.Execute(db, $"UPDATE settings SET value = '{value}' WHERE key = 'expiry_minutes';");
        }

        Assert.Throws<StoreException>(() => s.Query("W1", q => q.OnFeature("002-colony-store")));
    }
}
