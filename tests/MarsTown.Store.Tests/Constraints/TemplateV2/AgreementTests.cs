using System.Text.RegularExpressions;
using MarsTown.Store.Tests.Harness;
using MarsTown.Store.Tests.Scenarios.TemplateV2;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Constraints.TemplateV2;

/// <summary>
/// Contract section 1: the C# validator and the SQL triggers agree on every case (accepted or rejected, the same
/// field and message first). Cases that need other events (first-wins, earlier events) are trigger-only.
/// </summary>
public sealed partial class AgreementTests
{
    public static TheoryData<string, string> AllCases()
    {
        var data = new TheoryData<string, string>();
        foreach (var rows in new IEnumerable<object[]>[]
        {
            MalformedReports.Cases, MalformedReports.AtTheLimit,
            V2Cases.DetailOfVersion1KindsRejected, V2Cases.DetailOfVersion1KindsAccepted,
            V2Cases.ConversationRejected, V2Cases.ConversationAccepted,
            V2Cases.DecisionShapesRejected, V2Cases.DecisionShapesAccepted,
            V2Cases.RecordKindsRejected, V2Cases.RecordKindsAccepted,
        })
        {
            foreach (var row in rows)
            {
                data.Add((string)row[0], (string)row[1]);
            }
        }

        foreach (var kind in ReportTemplate.Version2Kinds)
        {
            data.Add($"{kind} in version 1", V2Cases.Make(kind, null, version: 1));
        }

        data.Add("version 3", Reports.Make(version: 3));
        data.Add("two bugs wrong in different keys", V2Cases.Make("bug_found", """{"count":2,"bugs":[{"id":"a"},{"description":"d"}]}"""));
        data.Add("bad version and bad detail", """{"template_version":2,"actor":"robot","agent":"Hodor","kind":"bug_found","detail":{"count":-1}}""");
        data.Add("results wrong twice", V2Cases.Make("test_result", """{"source":"x","outcome":"unreadable","results":[{"test":"t","result":"red","bug":""}]}"""));
        return data;
    }

    [Theory]
    [MemberData(nameof(AllCases))]
    public void The_validator_and_the_trigger_agree(string name, string report)
    {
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

        var validator = validation.Reasons.Count == 0 ? null : $"{validation.Reasons[0].Field}: {validation.Reasons[0].Message}";
        Assert.True(validator == trigger, $"{name}: validator {validator ?? "accepts"}, trigger {trigger ?? "accepts"}");
    }

    [GeneratedRegex(@"^SQLite Error \d+: '(.*)'\.$", RegexOptions.Singleline)]
    private static partial Regex TriggerMessage();
}
