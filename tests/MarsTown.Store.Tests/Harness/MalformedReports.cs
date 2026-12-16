namespace MarsTown.Store.Tests.Harness;

/// <summary>
/// Malformed reports with the first reason each must be rejected for (field and message).
/// Shared by the command path (US2) and the direct-insert path (FR-013) so both apply the same rules.
/// </summary>
public static class MalformedReports
{
    public const string Kinds = "started, progress, done, question, bug_found, decision, narration, spec_status, answer, decision_request, decision_acted, test_result, alien_closed, suggestion, finding, resolved";

    public const string Fields = "template_version, actor, agent, kind, feature, place_type, message, detail";

    private const string Head = "\"template_version\":1,\"actor\":\"agent\"";

    public static TheoryData<string, string, string, string> Cases => new()
    {
        { "missing agent", $$"""{{{Head}},"kind":"started"}""", "agent", "required field 'agent' is missing" },
        { "unknown version", """{"template_version":3,"actor":"agent","agent":"Hodor","kind":"started"}""", "template_version", "unknown template version 3; accepted versions: 1, 2" },
        { "not JSON", """{"template_version":1,""", "$", "not valid JSON" },
        { "unknown kind", $$"""{{{Head}},"agent":"Hodor","kind":"dance"}""", "kind", $"unknown kind 'dance'; allowed kinds: {Kinds}" },
        { "not an object", "[1,2]", "$", "report must be a JSON object" },
        { "unknown field", $$"""{{{Head}},"agent":"Hodor","kind":"started","colour":"red"}""", "colour", $"unknown field 'colour'; allowed fields: {Fields}" },
        { "duplicate field", $$"""{{{Head}},"agent":"Hodor","agent":"Floyd","kind":"started"}""", "agent", "duplicate field 'agent'" },
        { "version as text", """{"template_version":"1","actor":"agent","agent":"Hodor","kind":"started"}""", "template_version", "'template_version' must be an integer" },
        { "version not whole", """{"template_version":1.5,"actor":"agent","agent":"Hodor","kind":"started"}""", "template_version", "'template_version' must be an integer" },
        { "missing version", """{"actor":"agent","agent":"Hodor","kind":"started"}""", "template_version", "required field 'template_version' is missing" },
        { "unknown actor", """{"template_version":1,"actor":"robot","agent":"Hodor","kind":"started"}""", "actor", "unknown actor 'robot'; allowed actors: commander, watney, agent" },
        { "missing actor", """{"template_version":1,"agent":"Hodor","kind":"started"}""", "actor", "required field 'actor' is missing" },
        { "agent not text", $$"""{{{Head}},"agent":5,"kind":"started"}""", "agent", "'agent' must be a string" },
        { "agent blank", $$"""{{{Head}},"agent":" \t ","kind":"started"}""", "agent", "'agent' must not be blank" },
        { "agent too long", $$"""{{{Head}},"agent":"{{new string('a', 65)}}","kind":"started"}""", "agent", "'agent' must be at most 64 characters" },
        { "missing kind", $$"""{{{Head}},"agent":"Hodor"}""", "kind", "required field 'kind' is missing" },
        { "feature null", $$"""{{{Head}},"agent":"Hodor","kind":"started","feature":null}""", "feature", "'feature' must be a string" },
        { "feature blank", $$"""{{{Head}},"agent":"Hodor","kind":"started","feature":""}""", "feature", "'feature' must not be blank" },
        { "feature too long", $$"""{{{Head}},"agent":"Hodor","kind":"started","feature":"{{new string('f', 129)}}"}""", "feature", "'feature' must be at most 128 characters" },
        { "place type blank", $$"""{{{Head}},"agent":"Hodor","kind":"started","place_type":"  "}""", "place_type", "'place_type' must not be blank" },
        { "place type empty", $$"""{{{Head}},"agent":"Hodor","kind":"started","place_type":""}""", "place_type", "'place_type' must not be blank" },
        { "place type too long", $$"""{{{Head}},"agent":"Hodor","kind":"started","place_type":"{{new string('p', 65)}}"}""", "place_type", "'place_type' must be at most 64 characters" },
        { "message not text", $$"""{{{Head}},"agent":"Hodor","kind":"started","message":7}""", "message", "'message' must be a string" },
        { "message too long", $$"""{{{Head}},"agent":"Hodor","kind":"started","message":"{{new string('m', 2001)}}"}""", "message", "'message' must be at most 2000 characters" },
        { "detail not object", $$"""{{{Head}},"agent":"Hodor","kind":"started","detail":"x"}""", "detail", "'detail' must be an object" },
        { "report too large", OfSize(65537), "$", "report is larger than 65536 bytes" },
        { "spec status without feature", SpecStatus(null, """{"status":"Planned"}"""), "feature", "required field 'feature' is missing for kind 'spec_status'" },
        { "spec status without detail", SpecStatus("002-colony-store", null), "detail", "required field 'detail' is missing for kind 'spec_status'" },
        { "spec status without status", SpecStatus("002-colony-store", """{"changed_by":"developer"}"""), "detail.status", "required field 'detail.status' is missing for kind 'spec_status'" },
        { "spec status not text", SpecStatus("002-colony-store", """{"status":1}"""), "detail.status", "'detail.status' must be a string" },
        { "spec status unknown", SpecStatus("002-colony-store", """{"status":"Done"}"""), "detail.status", "unknown status 'Done'; allowed statuses: Draft, Planned" },
        { "spec status lower case", SpecStatus("002-colony-store", """{"status":"planned"}"""), "detail.status", "unknown status 'planned'; allowed statuses: Draft, Planned" },
        { "spec status changed_by not text", SpecStatus("002-colony-store", """{"status":"Draft","changed_by":7}"""), "detail.changed_by", "'detail.changed_by' must be a string" },
        { "spec status changed_at not text", SpecStatus("002-colony-store", """{"status":"Draft","changed_at":null}"""), "detail.changed_at", "'detail.changed_at' must be a string" },
    };

    private static string SpecStatus(string? feature, string? detail) =>
        Reports.Make(agent: "Scrooge", kind: "spec_status", feature: feature, detailJson: detail);

    /// <summary>Reports exactly at each limit; all must be accepted.</summary>
    public static TheoryData<string, string> AtTheLimit => new()
    {
        { "64 KiB report", OfSize(65536) },
        { "64-character agent", $$"""{{{Head}},"agent":"{{new string('a', 64)}}","kind":"started"}""" },
        { "64-character place type", $$"""{{{Head}},"agent":"Hodor","kind":"started","place_type":"{{new string('p', 64)}}"}""" },
        { "128-character feature", $$"""{{{Head}},"agent":"Hodor","kind":"started","feature":"{{new string('f', 128)}}"}""" },
        { "2000-character message", $$"""{{{Head}},"agent":"Hodor","kind":"started","message":"{{new string('m', 2000)}}"}""" },
        { "2000 non-ASCII characters", $$"""{{{Head}},"agent":"Hodor","kind":"started","message":"{{string.Concat(Enumerable.Repeat("\U0001F680", 2000))}}"}""" },
    };

    /// <summary>A valid report of exactly <paramref name="bytes"/> UTF-8 bytes, padded inside its detail object.</summary>
    public static string OfSize(int bytes)
    {
        var start = "{" + Head + ",\"agent\":\"Hodor\",\"kind\":\"progress\",\"detail\":{\"pad\":\"";
        const string end = "\"}}";
        return start + new string('x', bytes - start.Length - end.Length) + end;
    }
}
