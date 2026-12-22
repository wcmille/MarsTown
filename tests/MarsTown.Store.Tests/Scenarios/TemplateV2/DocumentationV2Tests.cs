using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.TemplateV2;

/// <summary>
/// SC-006 for version 2: every v2 kind, detail key, value, shape, convention (contract 4.11), reserved name and view
/// is in docs/colony-report-template.md, in marstown --help and in marstown query --help; and the JSON contract
/// report-template-v2.schema.json matches the code.
/// </summary>
public sealed class DocumentationV2Tests
{
    public const string SchemaPath = "specs/002-colony-store/contracts/report-template-v2.schema.json";

    private static readonly string[] DetailKeys =
    [
        "count", "bugs", "bugs[].id", "bugs[].description", "bugs[].test", "bugs[].priority", "request", "replaces_event_id", "question_id",
        "subject_kind", "subject", "decision_id", "refused", "action", "actor", "reason", "target", "choice", "request_id",
        "type", "fingerprint", "items", "list_id", "remove_count", "overrides_rest_rule", "approval", "download_id", "state",
        "agent", "result", "source", "outcome", "sol", "results", "results[].test", "results[].result", "results[].bug",
        "alien", "id", "title", "needs_decision", "ref",
    ];

    private static readonly string[] Values =
    [
        "merge", "approve", "reject", "defer", "back_to_draft", "carol_list", "carol_approval", "download", "built", "destroyed",
        "house", "facility", "build-house", "demolish-house", "build-facility", "demolish-facility", "done", "agent", "game",
        "ok", "unreadable", "red", "green", "lost",
    ];

    private static readonly string[] Conventions =
    [
        "detail.red", "detail.code_change", "detail.event", "new_day_ok", "new_day_failed", "detail.sol", "detail.reason",
        "carol_sweep", "detail.list_id", "detail.removed", "detail.failed",
    ];

    private static readonly string[] ReservedNames = ["Commander", "Watney", "StatusSync", "MarsTown"];

    private static readonly string[] Views =
        ["open-questions", "pending-decisions", "decisions", "pending-actions", "subject-state", "--kind"];

    public static TheoryData<string> Sources => new() { "document", "marstown --help", "marstown query --help" };

    public static IEnumerable<string> Terms =>
        DetailKeys.Select(k => $"`detail.{k}`")
            .Concat(Values.Select(v => $"`{v}`"))
            .Concat(Conventions.Select(c => $"`{c}`"))
            .Concat(ReservedNames.Select(n => $"`{n}`"))
            .Concat(Views)
            .Concat(["already handled", "`template_version` 2"]);

    [Theory]
    [MemberData(nameof(Sources))]
    public void Every_version_2_term_is_named(string source)
    {
        var text = source == "document"
            ? File.ReadAllText(RepoFiles.PathOf(TemplateDocumentationTests.DocumentPath))
            : Command.Run(Path.GetTempPath(), new TestClock(), null, [.. source.Split(' ').Skip(1)]).Text;

        var missing = Terms.Where(t => !text.Contains(t, StringComparison.Ordinal)).ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void The_json_schema_names_the_same_versions_actors_fields_and_kinds_as_the_code()
    {
        var schema = Schema();
        var properties = schema["properties"]!.AsObject();

        Assert.Equal(ReportTemplate.Fields, properties.Select(p => p.Key));
        Assert.Equal(ReportTemplate.Versions, Enum(properties["template_version"]!).Select(v => (int)v!));
        Assert.Equal(ReportTemplate.Actors, Enum(properties["actor"]!).Select(v => (string)v!));
        Assert.Equal(ReportTemplate.Kinds, Enum(properties["kind"]!).Select(v => (string)v!));
        var version1 = schema["allOf"]!.AsArray().Single(a => (int?)a!["if"]!["properties"]!["template_version"]?["const"] == 1 && a["if"]!["properties"]!["kind"] is null);
        Assert.Equal(ReportTemplate.Version1Kinds, Enum(version1!["then"]!["properties"]!["kind"]!).Select(v => (string)v!));
    }

    /// <summary>018 T004 (FR-005): the schema gives a bug an optional whole-number priority of 1 to 3.</summary>
    [Fact]
    public void The_json_schema_gives_a_bug_an_optional_priority_of_1_to_3()
    {
        var bugFound = Schema()["allOf"]!.AsArray().Single(a =>
            (int?)a!["if"]!["properties"]!["template_version"]?["const"] == 2 && (string?)a["if"]!["properties"]!["kind"]?["const"] == "bug_found");
        var bug = bugFound!["then"]!["properties"]!["detail"]!["properties"]!["bugs"]!["items"]!;

        var priority = bug["properties"]!["priority"]!;

        Assert.Equal(("integer", 1, 3), ((string?)priority["type"], (int?)priority["minimum"], (int?)priority["maximum"]));
        Assert.DoesNotContain("priority", bug["required"]!.AsArray().Select(k => (string?)k));
    }

    [Fact]
    public void Each_detail_key_the_schema_requires_is_required_by_the_validator()
    {
        var checkedKeys = 0;
        foreach (var (kind, keys) in RequiredDetailKeys())
        {
            var example = JsonNode.Parse(Examples[kind])!.AsObject();
            Assert.True(ReportValidator.Validate(V2Cases.Make(kind, example.ToJsonString())).IsValid, $"{kind} example");
            foreach (var key in keys)
            {
                var without = example.DeepClone().AsObject();
                without.Remove(key);

                var reasons = ReportValidator.Validate(V2Cases.Make(kind, without.ToJsonString())).Reasons;

                Assert.True(reasons.Count > 0 && reasons[0].Field == $"detail.{key}", $"{kind} without {key}: {string.Join("; ", reasons)}");
                checkedKeys++;
            }
        }

        Assert.Equal(16, checkedKeys);
    }

    private static readonly Dictionary<string, string> Examples = new()
    {
        ["bug_found"] = """{"count":0,"bugs":[]}""",
        ["test_result"] = """{"source":"agent","outcome":"ok","results":[]}""",
        ["alien_closed"] = """{"alien":"a1","reason":"lost"}""",
        ["answer"] = """{"question_id":1}""",
        ["decision_request"] = """{"subject_kind":"merge","subject":"b"}""",
        ["decision_acted"] = """{"decision_id":1}""",
        ["suggestion"] = """{"id":"x1","title":"t"}""",
        ["finding"] = """{"id":"s1","title":"t"}""",
        ["resolved"] = """{"ref":"x1"}""",
    };

    /// <summary>For each version 2 kind in the schema's allOf: the detail keys its "then" requires.</summary>
    private static IEnumerable<(string Kind, string[] Keys)> RequiredDetailKeys() =>
        Schema()["allOf"]!.AsArray()
            .Where(a => (int?)a!["if"]!["properties"]!["template_version"]?["const"] == 2)
            .Select(a => (
                (string)a!["if"]!["properties"]!["kind"]!["const"]!,
                a["then"]!["properties"]!["detail"]!["required"]!.AsArray().Select(k => (string)k!).ToArray()));

    private static JsonArray Enum(JsonNode property) => property["enum"]!.AsArray();

    private static JsonObject Schema() => JsonNode.Parse(File.ReadAllText(RepoFiles.PathOf(SchemaPath)))!.AsObject();
}
