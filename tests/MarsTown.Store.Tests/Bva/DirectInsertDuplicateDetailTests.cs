using System.Text.RegularExpressions;
using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Bva;

/// <summary>FR-013 and template-v2.md section 1: the validator and the insert trigger enforce the same rules.</summary>
public sealed partial class DirectInsertDuplicateDetailTests
{
    // Boundary: a key repeated inside detail (two occurrences, the smallest duplicate). The validator rejects it;
    // the insert trigger only checks duplicates among the top-level keys, so a direct insert stores it.
    [Fact]
    public void A_direct_insert_with_a_duplicate_detail_status_is_rejected_like_the_validator_rejects_it()
    {
        const string report = """
            {"template_version":1,"actor":"agent","agent":"Scrooge","kind":"spec_status","feature":"002-colony-store","detail":{"status":"Draft","status":"Planned"}}
            """;
        var validation = ReportValidator.Validate(report);
        using var s = V2Run.StoreWithOneEvent();
        using var db = s.OpenDatabase();
        string? trigger = null;
        try
        {
            DirectSql.Insert(db, s.WorktreePath, "b1", report);
        }
        catch (SqliteException e)
        {
            trigger = TriggerMessage().Match(e.Message) is { Success: true } m ? m.Groups[1].Value : e.Message;
        }

        Assert.Equal("detail.status: duplicate field 'detail.status'", $"{validation.Reasons[0].Field}: {validation.Reasons[0].Message}");
        Assert.Equal("detail.status: duplicate field 'detail.status'", trigger);
    }

    [GeneratedRegex(@"^SQLite Error \d+: '(.*)'\.$", RegexOptions.Singleline)]
    private static partial Regex TriggerMessage();
}
