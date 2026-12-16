using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>User Story 2 - A malformed report is rejected.</summary>
public sealed class Us2RejectionTests
{
    [Fact]
    public void US2_1_a_report_without_agent_is_rejected_naming_the_field_and_the_store_keeps_one_event()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        var before = StoreBytes(s);

        var result = s.Report("W1", """{"template_version":1,"actor":"agent","kind":"started"}""");

        s.Expect("""{"status":"rejected","reasons":[{"field":"agent","message":"required field 'agent' is missing"}]}""", result);
        Assert.Equal(before, StoreBytes(s));
        Assert.Equal(1, s.EventCount());
    }

    [Fact]
    public void US2_2_an_unknown_template_version_is_rejected_naming_the_accepted_versions()
    {
        using var s = new ScenarioScript("W1");

        var result = s.Report("W1", Reports.Make(version: 7));

        s.Expect("""{"status":"rejected","reasons":[{"field":"template_version","message":"unknown template version 7; accepted versions: 1, 2"}]}""", result);
    }

    [Fact]
    public void US2_3_text_that_is_not_JSON_is_rejected_as_not_valid_JSON()
    {
        using var s = new ScenarioScript("W1");

        var result = s.Report("W1", "Hodor is building feature 002");

        s.Expect("""{"status":"rejected","reasons":[{"field":"$","message":"not valid JSON"}]}""", result);
    }

    [Fact]
    public void US2_4_an_unknown_kind_is_rejected_naming_the_allowed_kinds()
    {
        using var s = new ScenarioScript("W1");

        var result = s.Report("W1", Reports.Make(kind: "dance"));

        s.Expect(
            $$"""{"status":"rejected","reasons":[{"field":"kind","message":"unknown kind 'dance'; allowed kinds: {{MalformedReports.Kinds}}"}]}""",
            result);
    }

    [Theory]
    [MemberData(nameof(MalformedReports.Cases), MemberType = typeof(MalformedReports))]
    public void A_malformed_report_is_rejected_with_its_reason_and_leaves_the_store_byte_for_byte_unchanged(
        string name, string report, string field, string message)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        var before = StoreBytes(s);

        var result = s.Report("W1", report);

        Assert.Equal("rejected", (string?)result["status"]);
        var first = result["reasons"]![0]!;
        Assert.True(field == (string?)first["field"] && message == (string?)first["message"], $"{name}: got {first.ToJsonString()}");
        Assert.Equal(before, StoreBytes(s));
    }

    [Theory]
    [MemberData(nameof(MalformedReports.AtTheLimit), MemberType = typeof(MalformedReports))]
    public void A_report_exactly_at_a_limit_is_stored(string name, string report)
    {
        using var s = new ScenarioScript("W1");

        var result = s.Report("W1", report);

        Assert.True((string?)result["status"] == "stored", $"{name}: got {result.ToJsonString()}");
    }

    [Fact]
    public void Every_problem_of_a_report_is_named()
    {
        using var s = new ScenarioScript("W1");

        var result = s.Report("W1", """{"template_version":1,"actor":"robot","kind":"dance","extra":true}""");

        var fields = result["reasons"]!.AsArray().Select(r => (string)r!["field"]!).ToArray();
        Assert.Equal(new[] { "extra", "actor", "agent", "kind" }, fields);
    }

    [Fact]
    public void A_rejected_first_report_creates_no_database()
    {
        using var s = new ScenarioScript("W1");

        s.Report("W1", "not JSON");

        Assert.False(Directory.Exists(Path.GetDirectoryName(s.Repo.DatabasePath)));
    }

    /// <summary>Every byte of the store's files (database and its WAL), by file name.</summary>
    private static string StoreBytes(ScenarioScript s)
    {
        var folder = Path.GetDirectoryName(s.Repo.DatabasePath)!;
        return string.Join('|', Directory.GetFiles(folder).Order(StringComparer.Ordinal)
            .Select(f => Path.GetFileName(f) + ":" + Convert.ToHexString(File.ReadAllBytes(f))));
    }
}
