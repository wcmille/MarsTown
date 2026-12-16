namespace MarsTown.Store.Tests.Harness;

/// <summary>
/// Template version 2 cases (contracts/template-v2.md). Each case runs on a store that already holds one event
/// (id 1). Rejected cases give the first reason; both the validator and the insert trigger must give it.
/// </summary>
public static class V2Cases
{
    public static string Make(string kind, string? detailJson, int version = 2, string agent = "Hodor", string actor = "agent", string? feature = null) =>
        Reports.Make(agent: agent, actor: actor, kind: kind, version: version, detailJson: detailJson, feature: feature);

    private static string Bugs(int count, string bugs) => Make("bug_found", $$"""{"count":{{count}},"bugs":{{bugs}}}""");

    private static string Pad(char c, int n) => new(c, n);

    /// <summary>Contract 4.1, 4.4, 4.9: the v2 detail of version 1 kinds.</summary>
    public static TheoryData<string, string, string, string> DetailOfVersion1KindsRejected => new()
    {
        { "bug_found without detail", Make("bug_found", null), "detail", "required field 'detail' is missing for kind 'bug_found'" },
        { "count missing", Make("bug_found", """{"bugs":[]}"""), "detail.count", "required field 'detail.count' is missing for kind 'bug_found'" },
        { "count negative", Bugs(-1, "[]"), "detail.count", "'detail.count' must be a whole number of 0 or more" },
        { "count fractional", Make("bug_found", """{"count":1.5,"bugs":[]}"""), "detail.count", "'detail.count' must be a whole number of 0 or more" },
        { "count as text", Make("bug_found", """{"count":"0","bugs":[]}"""), "detail.count", "'detail.count' must be a whole number of 0 or more" },
        { "bugs missing", Make("bug_found", """{"count":0}"""), "detail.bugs", "required field 'detail.bugs' is missing for kind 'bug_found'" },
        { "bugs not array", Make("bug_found", """{"count":0,"bugs":{}}"""), "detail.bugs", "'detail.bugs' must be an array" },
        { "count is not the length", Bugs(2, """[{"id":"a","description":"d"}]"""), "detail.bugs", "'detail.bugs' must have exactly 'detail.count' (2) entries" },
        { "bug not object", Bugs(1, "[5]"), "detail.bugs[0]", "'detail.bugs[0]' must be an object" },
        { "bug id missing", Bugs(1, """[{"description":"d"}]"""), "detail.bugs[0].id", "required field 'detail.bugs[0].id' is missing for kind 'bug_found'" },
        { "bug id not text", Bugs(1, """[{"id":7,"description":"d"}]"""), "detail.bugs[0].id", "'detail.bugs[0].id' must be a string" },
        { "bug id blank", Bugs(1, """[{"id":" ","description":"d"}]"""), "detail.bugs[0].id", "'detail.bugs[0].id' must not be blank" },
        { "bug id too long", Bugs(1, $$"""[{"id":"{{Pad('i', 65)}}","description":"d"}]"""), "detail.bugs[0].id", "'detail.bugs[0].id' must be at most 64 characters" },
        { "description missing", Bugs(1, """[{"id":"a"}]"""), "detail.bugs[0].description", "required field 'detail.bugs[0].description' is missing for kind 'bug_found'" },
        { "description not text", Bugs(1, """[{"id":"a","description":["x"]}]"""), "detail.bugs[0].description", "'detail.bugs[0].description' must be a string" },
        { "description too long", Bugs(1, $$"""[{"id":"a","description":"{{Pad('d', 501)}}"}]"""), "detail.bugs[0].description", "'detail.bugs[0].description' must be at most 500 characters" },
        { "test blank", Bugs(1, """[{"id":"a","description":"d","test":""}]"""), "detail.bugs[0].test", "'detail.bugs[0].test' must not be blank" },
        { "test too long", Bugs(1, $$"""[{"id":"a","description":"d","test":"{{Pad('t', 257)}}"}]"""), "detail.bugs[0].test", "'detail.bugs[0].test' must be at most 256 characters" },
        { "second bug wrong", Bugs(2, """[{"id":"a","description":"d"},{"id":"b"}]"""), "detail.bugs[1].description", "required field 'detail.bugs[1].description' is missing for kind 'bug_found'" },
        { "duplicate bug id", Bugs(2, """[{"id":"a","description":"d"},{"id":"a","description":"e"}]"""), "detail.bugs[1].id", "duplicate bug id 'a'" },
        { "request blank", Make("question", """{"request":""}"""), "detail.request", "'detail.request' must not be blank" },
        { "request too long", Make("question", $$"""{"request":"{{Pad('r', 65)}}"}"""), "detail.request", "'detail.request' must be at most 64 characters" },
        { "request not text", Make("question", """{"request":5}"""), "detail.request", "'detail.request' must be a string" },
        { "replaces zero", Make("narration", """{"replaces_event_id":0}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
        { "replaces negative", Make("narration", """{"replaces_event_id":-3}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
        { "replaces fractional", Make("narration", """{"replaces_event_id":1.5}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
        { "replaces as text", Make("narration", """{"replaces_event_id":"1"}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
    };

    public static TheoryData<string, string> DetailOfVersion1KindsAccepted => new()
    {
        { "no bugs", Bugs(0, "[]") },
        { "two bugs at the limits", Bugs(2, $$"""[{"id":"{{Pad('i', 64)}}","description":"{{Pad('d', 500)}}","test":"{{Pad('t', 256)}}"},{"id":"b","description":"","extra":1}]""") },
        { "version 1 bug_found without detail", Make("bug_found", null, version: 1) },
        { "version 1 bug_found keeps free detail", Make("bug_found", """{"count":-5}""", version: 1) },
        { "desk question", Make("question", null) },
        { "typed request", Make("question", """{"request":"download"}""") },
        { "narration replacing event 1", Make("narration", """{"replaces_event_id":1}""") },
        { "narration of its own", Make("narration", """{"other":true}""") },
        { "version 1 narration keeps free detail", Make("narration", """{"replaces_event_id":0}""", version: 1) },
    };
}
