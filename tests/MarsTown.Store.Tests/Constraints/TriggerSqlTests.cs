using System.Security.Cryptography;
using System.Text;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>
/// The insert triggers a new database gets, the detail rules among them, are exactly the SQL this pin recorded:
/// a change to how the rules are written must leave the generated SQL byte for byte as it was.
/// </summary>
public sealed class TriggerSqlTests
{
    // SHA-256 of the triggers' SQL (line ends as LF). Recorded on 2026-12-21 before DetailRules was refactored, and re-recorded after PR 6 added the repeated-key trigger line (verified equal to the SQL of PR 6 before the refactor).
    // Re-recorded on 2026-12-22 for 018 T003: the bug_found rules gained the optional 'detail.bugs[].priority' rule (1, 2 or 3); the old hash was f92ba717...16394bf and failed first.
    private const string RecordedSha256 = "ea13e6452568e4e982faa49e81040ad9ce7014dd0cda13989f29e7fa787029c1";

    [Fact]
    public void The_triggers_of_a_new_database_are_the_recorded_sql()
    {
        using var s = new TempStore();
        s.Store().EnsureDatabase();
        using var db = s.OpenDatabase();

        var sql = (string)DirectSql.Scalar(db, "SELECT group_concat(sql, char(10)) FROM (SELECT sql FROM sqlite_master WHERE type = 'trigger' ORDER BY name);")!;
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sql.Replace("\r\n", "\n", StringComparison.Ordinal))));

        Assert.Equal(RecordedSha256, hash);
    }
}
