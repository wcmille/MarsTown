using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Scenarios.TemplateV2;

/// <summary>Template v2, contract section 2: versioning.</summary>
public sealed class VersionTests
{
    public const string AllKinds =
        "started, progress, done, question, bug_found, decision, narration, spec_status, "
        + "answer, decision_request, decision_acted, test_result, alien_closed, suggestion, finding, resolved";

    [Fact]
    public void Version_2_is_accepted_beside_version_1_and_both_are_read()
    {
        using var s = new ScenarioScript("W1");

        s.Report("W1", Reports.Make(agent: "Hodor", version: 1));
        var stored = s.Report("W1", Reports.Make(agent: "Floyd", kind: "progress", version: 2));

        Assert.Equal("stored", (string?)stored["status"]);
        var history = s.History();
        Assert.Equal(new long[] { 1, 2 }, history["rows"]!.AsArray().Select(r => (long)r!["template_version"]!));
        Assert.Empty(history["skipped"]!.AsArray());
    }

    [Theory]
    [InlineData("answer")]
    [InlineData("decision_request")]
    [InlineData("decision_acted")]
    [InlineData("test_result")]
    [InlineData("alien_closed")]
    [InlineData("suggestion")]
    [InlineData("finding")]
    [InlineData("resolved")]
    public void A_v2_only_kind_in_a_version_1_report_is_rejected_naming_version_2(string kind)
    {
        using var s = new ScenarioScript("W1");
        var report = Reports.Make(kind: kind, version: 1);

        var result = s.Report("W1", report);
        using var db = OpenAfterFirstReport(s);
        var error = Assert.Throws<SqliteException>(() => DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", report));

        var expected = $"kind '{kind}' needs template_version 2";
        s.Expect($$"""{"status":"rejected","reasons":[{"field":"kind","message":"{{expected}}"}]}""", result);
        Assert.Contains($"kind: {expected}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Version_3_is_rejected_naming_the_accepted_versions_1_and_2()
    {
        using var s = new ScenarioScript("W1");

        var result = s.Report("W1", Reports.Make(version: 3));

        s.Expect("""{"status":"rejected","reasons":[{"field":"template_version","message":"unknown template version 3; accepted versions: 1, 2"}]}""", result);
    }

    [Fact]
    public void An_unknown_kind_names_every_kind_and_an_unknown_field_is_still_rejected_in_version_2()
    {
        using var s = new ScenarioScript("W1");

        var kind = s.Report("W1", Reports.Make(kind: "dance", version: 2));
        var field = s.Report("W1", """{"template_version":2,"actor":"agent","agent":"Hodor","kind":"started","colour":"red"}""");

        s.Expect($$"""{"status":"rejected","reasons":[{"field":"kind","message":"unknown kind 'dance'; allowed kinds: {{AllKinds}}"}]}""", kind);
        Assert.Equal("colour", (string?)field["reasons"]![0]!["field"]);
    }

    [Fact]
    public void A_newer_version_row_is_listed_under_skipped_by_this_reader()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(version: 2));
        using (var db = s.OpenDatabase())
        {
            DirectSql.Execute(db, "INSERT INTO template_versions (version) VALUES (3);");
            DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(agent: "Future", version: 3));
        }

        JsonAssert.Equal("""[{"event_id":2,"template_version":3}]""", s.History()["skipped"]);
    }

    /// <summary>The store exists after one valid report; the connection is for direct inserts.</summary>
    private static SqliteConnection OpenAfterFirstReport(ScenarioScript s)
    {
        s.Report("W1", Reports.Make(agent: "First"));
        return s.OpenDatabase();
    }
}
