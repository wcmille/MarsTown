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
        { "priority zero (018)", Bugs(1, """[{"id":"a","description":"d","priority":0}]"""), "detail.bugs[0].priority", "'detail.bugs[0].priority' must be 1, 2 or 3" },
        { "priority four (018)", Bugs(1, """[{"id":"a","description":"d","priority":4}]"""), "detail.bugs[0].priority", "'detail.bugs[0].priority' must be 1, 2 or 3" },
        { "priority fractional (018)", Bugs(1, """[{"id":"a","description":"d","priority":1.5}]"""), "detail.bugs[0].priority", "'detail.bugs[0].priority' must be 1, 2 or 3" },
        { "priority as a word (018)", Bugs(1, """[{"id":"a","description":"d","priority":"high"}]"""), "detail.bugs[0].priority", "'detail.bugs[0].priority' must be 1, 2 or 3" },
        { "priority as text of a number (018)", Bugs(1, """[{"id":"a","description":"d","priority":"1"}]"""), "detail.bugs[0].priority", "'detail.bugs[0].priority' must be 1, 2 or 3" },
        { "priority true (018)", Bugs(1, """[{"id":"a","description":"d","priority":true}]"""), "detail.bugs[0].priority", "'detail.bugs[0].priority' must be 1, 2 or 3" },
        { "priority null (018)", Bugs(1, """[{"id":"a","description":"d","priority":null}]"""), "detail.bugs[0].priority", "'detail.bugs[0].priority' must be 1, 2 or 3" },
        { "second bug priority wrong (018)", Bugs(2, """[{"id":"a","description":"d","priority":1},{"id":"b","description":"e","priority":-1}]"""), "detail.bugs[1].priority", "'detail.bugs[1].priority' must be 1, 2 or 3" },
        { "request blank", Make("question", """{"request":""}"""), "detail.request", "'detail.request' must not be blank" },
        { "request too long", Make("question", $$"""{"request":"{{Pad('r', 65)}}"}"""), "detail.request", "'detail.request' must be at most 64 characters" },
        { "request not text", Make("question", """{"request":5}"""), "detail.request", "'detail.request' must be a string" },
        { "replaces zero", Make("narration", """{"replaces_event_id":0}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
        { "replaces negative", Make("narration", """{"replaces_event_id":-3}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
        { "replaces fractional", Make("narration", """{"replaces_event_id":1.5}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
        { "replaces as text", Make("narration", """{"replaces_event_id":"1"}"""), "detail.replaces_event_id", "'detail.replaces_event_id' must be a whole number greater than 0" },
    };

    private static string Choice(string detail) => Make("decision", detail, agent: "Commander", actor: "commander");

    /// <summary>Contract 4.5 to 4.7 and decision shape 2: the shape rules of the conversation kinds.</summary>
    public static TheoryData<string, string, string, string> ConversationRejected => new()
    {
        { "answer without detail", Make("answer", null, agent: "Commander", actor: "commander"), "detail", "required field 'detail' is missing for kind 'answer'" },
        { "answer without question", Make("answer", "{}"), "detail.question_id", "required field 'detail.question_id' is missing for kind 'answer'" },
        { "answer question zero", Make("answer", """{"question_id":0}"""), "detail.question_id", "'detail.question_id' must be a whole number greater than 0" },
        { "answer question as text", Make("answer", """{"question_id":"2"}"""), "detail.question_id", "'detail.question_id' must be a whole number greater than 0" },
        { "request without subject kind", Make("decision_request", """{"subject":"b1"}"""), "detail.subject_kind", "required field 'detail.subject_kind' is missing for kind 'decision_request'" },
        { "request subject kind unknown", Make("decision_request", """{"subject_kind":"deploy","subject":"b1"}"""), "detail.subject_kind", "unknown value 'deploy' for 'detail.subject_kind'; allowed: merge" },
        { "request subject kind not text", Make("decision_request", """{"subject_kind":1,"subject":"b1"}"""), "detail.subject_kind", "'detail.subject_kind' must be a string" },
        { "request without subject", Make("decision_request", """{"subject_kind":"merge"}"""), "detail.subject", "required field 'detail.subject' is missing for kind 'decision_request'" },
        { "request subject blank", Make("decision_request", """{"subject_kind":"merge","subject":" "}"""), "detail.subject", "'detail.subject' must not be blank" },
        { "request subject too long", Make("decision_request", $$"""{"subject_kind":"merge","subject":"{{Pad('s', 257)}}"}"""), "detail.subject", "'detail.subject' must be at most 256 characters" },
        { "acted without decision", Make("decision_acted", "{}"), "detail.decision_id", "required field 'detail.decision_id' is missing for kind 'decision_acted'" },
        { "acted decision negative", Make("decision_acted", """{"decision_id":-1}"""), "detail.decision_id", "'detail.decision_id' must be a whole number greater than 0" },
        { "choice unknown", Choice("""{"choice":"maybe"}"""), "detail.choice", "unknown value 'maybe' for 'detail.choice'; allowed: approve, reject, defer, back_to_draft" },
        { "choice not text", Choice("""{"choice":5}"""), "detail.choice", "'detail.choice' must be a string" },
        { "approve without request", Choice("""{"choice":"approve"}"""), "detail.request_id", "required field 'detail.request_id' is missing for choice 'approve'" },
        { "reject without request", Choice("""{"choice":"reject"}"""), "detail.request_id", "required field 'detail.request_id' is missing for choice 'reject'" },
        { "defer without request", Choice("""{"choice":"defer"}"""), "detail.request_id", "required field 'detail.request_id' is missing for choice 'defer'" },
        { "approve request zero", Choice("""{"choice":"approve","request_id":0}"""), "detail.request_id", "'detail.request_id' must be a whole number greater than 0" },
        { "back to draft without subject", Choice("""{"choice":"back_to_draft"}"""), "detail.subject", "required field 'detail.subject' is missing for choice 'back_to_draft'" },
        { "back to draft subject too long", Choice($$"""{"choice":"back_to_draft","subject":"{{Pad('s', 129)}}"}"""), "detail.subject", "'detail.subject' must be at most 128 characters" },
    };

    public static TheoryData<string, string> ConversationAccepted => new()
    {
        { "merge request", Make("decision_request", """{"subject_kind":"merge","subject":"hodor/002-colony-store"}""", agent: "Picard") },
        { "back to draft", Choice("""{"choice":"back_to_draft","subject":"003-colony-model"}""") },
        { "defer names any event", Choice("""{"choice":"defer","request_id":1}""") },
        { "decision without a shape", Make("decision", """{"note":"free"}""") },
        { "version 1 decision keeps free detail", Make("decision", """{"choice":"maybe"}""", version: 1) },
    };

    private static string Refusal(string detail) => Make("decision", detail, agent: "Watney", actor: "watney");

    private static string Commanded(string detail) => Make("decision", detail, agent: "Commander", actor: "commander");

    private const string Refused = "\"refused\":true,\"action\":\"approve-merge\",\"actor\":\"agent\",\"reason\":\"only the commander approves\"";

    /// <summary>Contract 4.10: decision shapes 1, 3, 4 and 5.</summary>
    public static TheoryData<string, string, string, string> DecisionShapesRejected => new()
    {
        { "refused false", Refusal("""{"refused":false,"action":"a","actor":"agent","reason":"r"}"""), "detail.refused", "'detail.refused' must be true" },
        { "refused as text", Refusal("""{"refused":"yes","action":"a","actor":"agent","reason":"r"}"""), "detail.refused", "'detail.refused' must be true" },
        { "refusal without action", Refusal("""{"refused":true,"actor":"agent","reason":"r"}"""), "detail.action", "required field 'detail.action' is missing for a refusal" },
        { "refusal without actor", Refusal("""{"refused":true,"action":"a","reason":"r"}"""), "detail.actor", "required field 'detail.actor' is missing for a refusal" },
        { "refusal without reason", Refusal("""{"refused":true,"action":"a","actor":"agent"}"""), "detail.reason", "required field 'detail.reason' is missing for a refusal" },
        { "refusal action blank", Refusal("""{"refused":true,"action":"","actor":"agent","reason":"r"}"""), "detail.action", "'detail.action' must not be blank" },
        { "refusal target blank", Refusal($$"""{{{Refused}},"target":" "}"""), "detail.target", "'detail.target' must not be blank" },
        { "refusal reason too long", Refusal($$"""{"refused":true,"action":"a","actor":"agent","reason":"{{Pad('r', 2001)}}"}"""), "detail.reason", "'detail.reason' must be at most 2000 characters" },
        { "type unknown", Make("decision", """{"type":"carol_dance"}""", agent: "Carol"), "detail.type", "unknown value 'carol_dance' for 'detail.type'; allowed: carol_list, carol_approval" },
        { "list without fingerprint", Make("decision", """{"type":"carol_list","items":[]}""", agent: "Carol"), "detail.fingerprint", "required field 'detail.fingerprint' is missing for type 'carol_list'" },
        { "list without items", Make("decision", """{"type":"carol_list","fingerprint":"ab"}""", agent: "Carol"), "detail.items", "required field 'detail.items' is missing for type 'carol_list'" },
        { "list items not array", Make("decision", """{"type":"carol_list","fingerprint":"ab","items":{}}""", agent: "Carol"), "detail.items", "'detail.items' must be an array" },
        { "approval without list", Commanded("""{"type":"carol_approval","remove_count":1,"overrides_rest_rule":[]}"""), "detail.list_id", "required field 'detail.list_id' is missing for type 'carol_approval'" },
        { "approval list zero", Commanded("""{"type":"carol_approval","list_id":0,"remove_count":1,"overrides_rest_rule":[]}"""), "detail.list_id", "'detail.list_id' must be a whole number greater than 0" },
        { "approval count negative", Commanded("""{"type":"carol_approval","list_id":3,"remove_count":-1,"overrides_rest_rule":[]}"""), "detail.remove_count", "'detail.remove_count' must be a whole number of 0 or more" },
        { "approval without overrides", Commanded("""{"type":"carol_approval","list_id":3,"remove_count":1}"""), "detail.overrides_rest_rule", "required field 'detail.overrides_rest_rule' is missing for type 'carol_approval'" },
        { "approval overrides not array", Commanded("""{"type":"carol_approval","list_id":3,"remove_count":1,"overrides_rest_rule":true}"""), "detail.overrides_rest_rule", "'detail.overrides_rest_rule' must be an array" },
        { "download approval unknown", Commanded("""{"approval":"upload","download_id":"x"}"""), "detail.approval", "unknown value 'upload' for 'detail.approval'; allowed: download" },
        { "download without id", Commanded("""{"approval":"download"}"""), "detail.download_id", "required field 'detail.download_id' is missing for a download approval" },
        { "download id blank", Commanded("""{"approval":"download","download_id":" "}"""), "detail.download_id", "'detail.download_id' must not be blank" },
        { "state unknown", Commanded("""{"state":"burnt","subject":"facility","action":"demolish-facility","result":"done"}"""), "detail.state", "unknown value 'burnt' for 'detail.state'; allowed: built, destroyed" },
        { "state without subject", Commanded("""{"state":"built","action":"build-facility","result":"done"}"""), "detail.subject", "required field 'detail.subject' is missing for a state event" },
        { "state subject unknown", Commanded("""{"state":"built","subject":"barn","action":"build-facility","result":"done"}"""), "detail.subject", "unknown value 'barn' for 'detail.subject'; allowed: house, facility" },
        { "house without agent", Commanded("""{"state":"built","subject":"house","action":"build-house","result":"done"}"""), "detail.agent", "required field 'detail.agent' is missing for a house" },
        { "house agent blank", Commanded("""{"state":"built","subject":"house","agent":"","action":"build-house","result":"done"}"""), "detail.agent", "'detail.agent' must not be blank" },
        { "state without action", Commanded("""{"state":"built","subject":"facility","result":"done"}"""), "detail.action", "required field 'detail.action' is missing for a state event" },
        { "state action unknown", Commanded("""{"state":"built","subject":"facility","action":"paint","result":"done"}"""), "detail.action", "unknown value 'paint' for 'detail.action'; allowed: build-house, demolish-house, build-facility, demolish-facility" },
        { "state without result", Commanded("""{"state":"built","subject":"facility","action":"build-facility"}"""), "detail.result", "required field 'detail.result' is missing for a state event" },
        { "state result unknown", Commanded("""{"state":"built","subject":"facility","action":"build-facility","result":"pending"}"""), "detail.result", "unknown value 'pending' for 'detail.result'; allowed: done" },
        { "refused wins over a bad choice", Refusal("""{"refused":"no","choice":"approve","request_id":1}"""), "detail.refused", "'detail.refused' must be true" },
    };

    public static TheoryData<string, string> DecisionShapesAccepted => new()
    {
        { "refusal", Refusal($$"""{{{Refused}},"target":"hodor/002"}""") },
        { "carol list", Make("decision", """{"type":"carol_list","fingerprint":"ab12","items":[{"kind":"branch","name":"old"}]}""", agent: "Carol") },
        { "carol approval", Commanded("""{"type":"carol_approval","list_id":123,"remove_count":3,"overrides_rest_rule":["agent-a1"]}""") },
        { "download approval", Commanded("""{"approval":"download","download_id":"arXiv:2401.01234"}""") },
        { "house built", Commanded("""{"state":"built","subject":"house","agent":"Ada","action":"build-house","result":"done"}""") },
        { "facility destroyed", Commanded("""{"state":"destroyed","subject":"facility","action":"demolish-facility","result":"done"}""") },
        { "a refusal ignores a bad choice", Refusal($$"""{{{Refused}},"choice":"maybe"}""") },
        { "a choice ignores a bad state", Commanded("""{"choice":"back_to_draft","subject":"003-colony-model","state":"burnt"}""") },
        { "carol type ignores a bad approval", Commanded("""{"type":"carol_approval","list_id":1,"remove_count":0,"overrides_rest_rule":[],"approval":"upload"}""") },
        { "approval ignores a bad state", Commanded("""{"approval":"download","download_id":"x","state":"burnt"}""") },
    };

    private static string Results(string results, string outcome = "ok") =>
        Make("test_result", $$"""{"source":"agent","outcome":"{{outcome}}","results":{{results}}}""", agent: "Floyd");

    /// <summary>Contract 4.2, 4.3, 4.8: test results, closed aliens, suggestions, findings and their resolution.</summary>
    public static TheoryData<string, string, string, string> RecordKindsRejected => new()
    {
        { "test result without detail", Make("test_result", null), "detail", "required field 'detail' is missing for kind 'test_result'" },
        { "source missing", Make("test_result", """{"outcome":"ok","results":[]}"""), "detail.source", "required field 'detail.source' is missing for kind 'test_result'" },
        { "source unknown", Make("test_result", """{"source":"human","outcome":"ok","results":[]}"""), "detail.source", "unknown value 'human' for 'detail.source'; allowed: agent, game" },
        { "outcome missing", Make("test_result", """{"source":"game","results":[]}"""), "detail.outcome", "required field 'detail.outcome' is missing for kind 'test_result'" },
        { "outcome unknown", Make("test_result", """{"source":"game","outcome":"fine","results":[]}"""), "detail.outcome", "unknown value 'fine' for 'detail.outcome'; allowed: ok, unreadable" },
        { "sol negative", Make("test_result", """{"source":"game","outcome":"ok","sol":-1,"results":[]}"""), "detail.sol", "'detail.sol' must be a whole number of 0 or more" },
        { "results missing", Make("test_result", """{"source":"game","outcome":"ok"}"""), "detail.results", "required field 'detail.results' is missing for kind 'test_result'" },
        { "results not array", Make("test_result", """{"source":"game","outcome":"ok","results":"all green"}"""), "detail.results", "'detail.results' must be an array" },
        { "unreadable with results", Results("""[{"test":"t","result":"red"}]""", "unreadable"), "detail.results", "'detail.results' must be empty when 'detail.outcome' is 'unreadable'" },
        { "result not object", Results("[\"t\"]"), "detail.results[0]", "'detail.results[0]' must be an object" },
        { "test missing", Results("""[{"result":"red"}]"""), "detail.results[0].test", "required field 'detail.results[0].test' is missing for kind 'test_result'" },
        { "test blank", Results("""[{"test":"","result":"red"}]"""), "detail.results[0].test", "'detail.results[0].test' must not be blank" },
        { "test too long", Results($$"""[{"test":"{{Pad('t', 257)}}","result":"red"}]"""), "detail.results[0].test", "'detail.results[0].test' must be at most 256 characters" },
        { "result missing", Results("""[{"test":"t"}]"""), "detail.results[0].result", "required field 'detail.results[0].result' is missing for kind 'test_result'" },
        { "result unknown", Results("""[{"test":"t","result":"yellow"}]"""), "detail.results[0].result", "unknown value 'yellow' for 'detail.results[0].result'; allowed: red, green" },
        { "bug blank", Results("""[{"test":"t","result":"red","bug":" "}]"""), "detail.results[0].bug", "'detail.results[0].bug' must not be blank" },
        { "bug too long", Results($$"""[{"test":"t","result":"red","bug":"{{Pad('b', 65)}}"}]"""), "detail.results[0].bug", "'detail.results[0].bug' must be at most 64 characters" },
        { "bug on a green result", Results("""[{"test":"t","result":"red"},{"test":"u","result":"green","bug":"B1"}]"""), "detail.results[1].bug", "'detail.results[1].bug' is allowed only when the result is 'red'" },
        { "commit on a red result (009 US6)", Results("""[{"test":"t","result":"red","commit":"3f2a9c1"}]"""), "detail.results[0].commit", "'detail.results[0].commit' is allowed only when the result is 'green'" },
        { "commit not hex", Results("""[{"test":"t","result":"green","commit":"xyz1234"}]"""), "detail.results[0].commit", "'detail.results[0].commit' must be 7 to 64 hex characters" },
        { "commit of 6 characters", Results("""[{"test":"t","result":"green","commit":"3f2a9c"}]"""), "detail.results[0].commit", "'detail.results[0].commit' must be 7 to 64 hex characters" },
        { "commit of 65 characters", Results($$"""[{"test":"t","result":"green","commit":"{{Pad('a', 65)}}"}]"""), "detail.results[0].commit", "'detail.results[0].commit' must be at most 64 characters" },
        { "commit empty", Results("""[{"test":"t","result":"green","commit":""}]"""), "detail.results[0].commit", "'detail.results[0].commit' must not be blank" },
        { "commit not a string", Results("""[{"test":"t","result":"green","commit":3214567}]"""), "detail.results[0].commit", "'detail.results[0].commit' must be a string" },
        { "alien missing", Make("alien_closed", """{"reason":"lost"}""", agent: "MarsTown", actor: "commander"), "detail.alien", "required field 'detail.alien' is missing for kind 'alien_closed'" },
        { "alien blank", Make("alien_closed", """{"alien":" ","reason":"lost"}""", agent: "MarsTown", actor: "commander"), "detail.alien", "'detail.alien' must not be blank" },
        { "alien too long", Make("alien_closed", $$"""{"alien":"{{Pad('a', 129)}}","reason":"lost"}""", agent: "MarsTown", actor: "commander"), "detail.alien", "'detail.alien' must be at most 128 characters" },
        { "reason missing", Make("alien_closed", """{"alien":"a1"}""", agent: "MarsTown", actor: "commander"), "detail.reason", "required field 'detail.reason' is missing for kind 'alien_closed'" },
        { "reason not lost", Make("alien_closed", """{"alien":"a1","reason":"won"}""", agent: "MarsTown", actor: "commander"), "detail.reason", "unknown value 'won' for 'detail.reason'; allowed: lost" },
        { "suggestion without id", Make("suggestion", """{"title":"t"}""", agent: "Xavier"), "detail.id", "required field 'detail.id' is missing for kind 'suggestion'" },
        { "suggestion id too long", Make("suggestion", $$"""{"id":"{{Pad('i', 65)}}","title":"t"}""", agent: "Xavier"), "detail.id", "'detail.id' must be at most 64 characters" },
        { "suggestion without title", Make("suggestion", """{"id":"x1"}""", agent: "Xavier"), "detail.title", "required field 'detail.title' is missing for kind 'suggestion'" },
        { "suggestion title blank", Make("suggestion", """{"id":"x1","title":""}""", agent: "Xavier"), "detail.title", "'detail.title' must not be blank" },
        { "suggestion title too long", Make("suggestion", $$"""{"id":"x1","title":"{{Pad('t', 201)}}"}""", agent: "Xavier"), "detail.title", "'detail.title' must be at most 200 characters" },
        { "finding without id", Make("finding", """{"title":"t"}""", agent: "Scrooge"), "detail.id", "required field 'detail.id' is missing for kind 'finding'" },
        { "finding needs_decision as text", Make("finding", """{"id":"s1","title":"t","needs_decision":"yes"}""", agent: "Scrooge"), "detail.needs_decision", "'detail.needs_decision' must be true or false" },
        { "resolved without ref", Make("resolved", "{}"), "detail.ref", "required field 'detail.ref' is missing for kind 'resolved'" },
        { "resolved ref blank", Make("resolved", """{"ref":" "}"""), "detail.ref", "'detail.ref' must not be blank" },
        { "resolved ref too long", Make("resolved", $$"""{"ref":"{{Pad('r', 65)}}"}"""), "detail.ref", "'detail.ref' must be at most 64 characters" },
    };

    public static TheoryData<string, string> RecordKindsAccepted => new()
    {
        { "red and green results", Results("""[{"test":"t","result":"red","bug":"B1"},{"test":"u","result":"green"}]""") },
        { "a green result with a short fix commit (009 US6)", Results("""[{"test":"t","result":"green","commit":"3f2a9c1"}]""") },
        { "a green result with a full fix commit", Results("""[{"test":"t","result":"green","commit":"3f2a9c1b4d5e6f708192a3b4c5d6e7f8091a2b3c"}]""") },
        { "unreadable without results", Results("[]", "unreadable") },
        { "the game's run on a sol", Make("test_result", """{"source":"game","outcome":"ok","sol":3,"results":[]}""", agent: "MarsTown", actor: "commander") },
        { "alien lost", Make("alien_closed", """{"alien":"alien-7","reason":"lost"}""", agent: "MarsTown", actor: "commander") },
        { "suggestion at a place", Reports.Make(agent: "Xavier", kind: "suggestion", version: 2, placeType: "review-office", detailJson: """{"id":"x1","title":"Cheaper notes"}""") },
        { "finding that needs a decision", Make("finding", """{"id":"s1","title":"Status drift","needs_decision":true}""", agent: "Scrooge") },
        { "resolved naming nothing open", Make("resolved", """{"ref":"nothing-open"}""") },
    };

    public static TheoryData<string, string> DetailOfVersion1KindsAccepted => new()
    {
        { "no bugs", Bugs(0, "[]") },
        { "two bugs at the limits", Bugs(2, $$"""[{"id":"{{Pad('i', 64)}}","description":"{{Pad('d', 500)}}","test":"{{Pad('t', 256)}}"},{"id":"b","description":"","extra":1}]""") },
        { "version 1 bug_found without detail", Make("bug_found", null, version: 1) },
        { "version 1 bug_found keeps free detail", Make("bug_found", """{"count":-5}""", version: 1) },
        { "bug priorities 1, 2, 3 and none (018)", Bugs(4, """[{"id":"a","description":"d","priority":1},{"id":"b","description":"d","priority":2},{"id":"c","description":"d","priority":3},{"id":"e","description":"d"}]""") },
        { "version 1 bug_found keeps a free priority (018)", Make("bug_found", """{"count":1,"bugs":[{"id":"a","description":"d","priority":"urgent"}]}""", version: 1) },
        { "desk question", Make("question", null) },
        { "typed request", Make("question", """{"request":"download"}""") },
        { "narration replacing event 1", Make("narration", """{"replaces_event_id":1}""") },
        { "narration of its own", Make("narration", """{"other":true}""") },
        { "version 1 narration keeps free detail", Make("narration", """{"replaces_event_id":0}""", version: 1) },
    };
}
