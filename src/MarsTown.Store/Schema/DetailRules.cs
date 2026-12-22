using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>
/// The template version 2 detail rules (contracts/template-v2.md section 4), written once as SQL. The insert
/// trigger runs them on <c>NEW.report</c> and raises the first violation; <see cref="ReportValidator"/> runs the
/// same SQL on the report in an in-memory database and reports every violation. So the two cannot drift.
/// Rules that need other events (an earlier event, an open question) are in the trigger only (schema.sql).
/// </summary>
internal sealed class DetailRules
{
    private readonly List<string> selects = [];
    private readonly string report;
    private int order;

    private DetailRules(string report) => this.report = report;

    /// <summary>
    /// A compound SELECT of (ord, sub, field, message), one row per violated rule, for the report given by the SQL
    /// expression <paramref name="reportExpression"/> (for example <c>NEW.report</c> or a parameter).
    /// Sort by ord, then sub, for the order of the reasons.
    /// </summary>
    public static string Violations(string reportExpression)
    {
        var rules = new DetailRules(reportExpression);
        rules.Build();
        return string.Join("\nUNION ALL\n", rules.selects);
    }

    /// <summary>Every violated rule of a report that is a JSON object, in order.</summary>
    public static IReadOnlyList<Reason> Check(string reportJson)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT field, message FROM ({Violations("$report")}) ORDER BY ord, sub;";
        command.Parameters.AddWithValue("$report", reportJson);
        using var reader = command.ExecuteReader();
        var reasons = new List<Reason>();
        while (reader.Read())
        {
            reasons.Add(new Reason(reader.GetString(0), reader.GetString(1)));
        }

        return reasons;
    }

    private string Kind => $"json_extract({report}, '$.kind')";

    private string Version2 =>
        $"json_type({report}, '$.template_version') = 'integer' AND json_extract({report}, '$.template_version') >= 2";

    private static string Literal(string text) => "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";

    private static string Quoted(IEnumerable<string> values) => string.Join(", ", values.Select(Literal));

    /// <summary>Version 2 reports of these kinds with a detail object.</summary>
    private string Of(params string[] kinds) =>
        $"{Version2} AND {Kind} IN ({Quoted(kinds)}) AND json_type({report}, '$.detail') = 'object'";

    private void Build()
    {
        DetailRequired(
            "bug_found", "answer", "decision_request", "decision_acted", "test_result", "alien_closed", "suggestion", "finding", "resolved");
        BugFound();
        Text(Top("question", "request"), required: false, max: 64);
        Whole(Top("narration", "replaces_event_id"), required: false, min: 1);
        Conversation();
        OtherDecisionShapes();
        TestResult();
        Text(Top("alien_closed", "alien"), required: true, max: 128);
        Enum(Top("alien_closed", "reason"), required: true, null, "lost");
        Text(Top("suggestion", "id"), required: true, max: 64);
        Text(Top("suggestion", "title"), required: true, max: 200);
        Text(Top("finding", "id"), required: true, max: 64);
        Text(Top("finding", "title"), required: true, max: 200);
        Boolean(Top("finding", "needs_decision"));
        Text(Top("resolved", "ref"), required: true, max: 64);
    }

    /// <summary>Contract 4.2.</summary>
    private void TestResult()
    {
        Enum(Top("test_result", "source"), required: true, null, "agent", "game");
        Enum(Top("test_result", "outcome"), required: true, null, "ok", "unreadable");
        Whole(Top("test_result", "sol"), required: false, min: 0);
        var results = Top("test_result", "results");
        IsArray(results, required: true);
        Rule(
            $"{results.Gate} AND {results.Type} = 'array' AND json_extract({report}, '$.detail.outcome') = 'unreadable' "
            + $"AND json_array_length({report}, '$.detail.results') > 0",
            results.Field,
            Literal("'detail.results' must be empty when 'detail.outcome' is 'unreadable'"));
        ElementsAreObjects(results, "results");
        Text(Element(results, "results", "test"), required: true, max: 256);
        Enum(Element(results, "results", "result"), required: true, null, "red", "green");
        var bug = Element(results, "results", "bug");
        Text(bug, required: false, max: 64);
        Rule(
            $"{bug.Gate} AND {bug.Type} IS NOT NULL AND json_extract(e.value, '$.result') IS NOT 'red'",
            bug.Field,
            $"'''' || {bug.Field} || ''' is allowed only when the result is ''red'''",
            bug.From,
            bug.Sub);
        FixCommit(Element(results, "results", "commit"));
    }

    /// <summary>Amended by 009 US6: a green result's optional fix commit, 7 to 64 hex characters.</summary>
    private void FixCommit(Key commit)
    {
        Text(commit, required: false, max: 64);
        Rule(
            $"{commit.Gate} AND {commit.Type} = 'text' AND length({commit.Value}) > 0 AND length({commit.Value}) <= 64 "
            + $"AND (length({commit.Value}) < 7 OR {commit.Value} GLOB '*[^0-9a-fA-F]*')",
            commit.Field,
            Must(commit, "must be 7 to 64 hex characters"),
            commit.From,
            commit.Sub);
        Rule(
            $"{commit.Gate} AND {commit.Type} IS NOT NULL AND json_extract(e.value, '$.result') IS NOT 'green'",
            commit.Field,
            $"'''' || {commit.Field} || ''' is allowed only when the result is ''green'''",
            commit.From,
            commit.Sub);
    }

    private void Boolean(Key key) =>
        Rule($"{key.Gate} AND {key.Type} NOT IN ('true', 'false')", key.Field, Must(key, "must be true or false"), key.From, key.Sub);

    /// <summary>Contract 4.10: refusal (1), Carol's list and approval (3), download approval (4), state event (5).</summary>
    private void OtherDecisionShapes()
    {
        var refusal = DecisionShape(1);
        var aRefusal = Literal("a refusal");
        Rule($"{refusal} AND json_type({report}, '$.detail.refused') <> 'true'", Literal("detail.refused"), Literal("'detail.refused' must be true"));
        Text(TopIn(refusal, "action"), required: true, max: 256, missingFor: aRefusal);
        Text(TopIn(refusal, "actor"), required: true, max: 256, missingFor: aRefusal);
        Text(TopIn(refusal, "reason"), required: true, max: 2000, missingFor: aRefusal);
        Text(TopIn(refusal, "target"), required: false, max: 256);

        var carol = DecisionShape(3);
        var type = $"json_extract({report}, '$.detail.type')";
        var forType = $"'type ''' || {type} || ''''";
        Enum(TopIn(carol, "type"), required: false, null, "carol_list", "carol_approval");
        var list = $"{carol} AND {type} = 'carol_list'";
        Text(TopIn(list, "fingerprint"), required: true, max: 256, missingFor: forType);
        IsArray(TopIn(list, "items"), required: true, forType);
        var approval = $"{carol} AND {type} = 'carol_approval'";
        Whole(TopIn(approval, "list_id"), required: true, min: 1, forType);
        Whole(TopIn(approval, "remove_count"), required: true, min: 0, forType);
        IsArray(TopIn(approval, "overrides_rest_rule"), required: true, forType);

        var download = DecisionShape(4);
        Enum(TopIn(download, "approval"), required: false, null, "download");
        Text(TopIn(download, "download_id"), required: true, max: 256, missingFor: Literal("a download approval"));

        var state = DecisionShape(5);
        var aState = Literal("a state event");
        Enum(TopIn(state, "state"), required: false, null, "built", "destroyed");
        Enum(TopIn(state, "subject"), required: true, aState, "house", "facility");
        Text(TopIn($"{state} AND json_extract({report}, '$.detail.subject') = 'house'", "agent"), required: true, max: 64, missingFor: Literal("a house"));
        Text(TopIn($"{state} AND json_extract({report}, '$.detail.subject') IS NOT 'house'", "agent"), required: false, max: 64);
        Enum(TopIn(state, "action"), required: true, aState, "build-house", "demolish-house", "build-facility", "demolish-facility");
        Enum(TopIn(state, "result"), required: true, aState, "done");
    }

    /// <summary>
    /// The shape of a version 2 <c>decision</c>: the first of <c>refused</c>, <c>choice</c>, <c>type</c>,
    /// <c>approval</c>, <c>state</c> present in its detail (contract 4.10); 0 when none is.
    /// </summary>
    private string Shape =>
        $"CASE WHEN json_type({report}, '$.detail.refused') IS NOT NULL THEN 1 "
        + $"WHEN json_type({report}, '$.detail.choice') IS NOT NULL THEN 2 "
        + $"WHEN json_type({report}, '$.detail.type') IS NOT NULL THEN 3 "
        + $"WHEN json_type({report}, '$.detail.approval') IS NOT NULL THEN 4 "
        + $"WHEN json_type({report}, '$.detail.state') IS NOT NULL THEN 5 ELSE 0 END";

    private string DecisionShape(int shape) => $"{Of("decision")} AND {Shape} = {shape}";

    /// <summary>Contract 4.5 to 4.7 and decision shape 2 (the first-wins rules are in the trigger).</summary>
    private void Conversation()
    {
        Whole(Top("answer", "question_id"), required: true, min: 1);
        Enum(Top("decision_request", "subject_kind"), required: true, null, "merge");
        Text(Top("decision_request", "subject"), required: true, max: 256);
        Whole(Top("decision_acted", "decision_id"), required: true, min: 1);

        var choiceGate = DecisionShape(2);
        var choice = $"json_extract({report}, '$.detail.choice')";
        var forChoice = $"'choice ''' || {choice} || ''''";
        Enum(TopIn(choiceGate, "choice"), required: false, null, "approve", "reject", "defer", "back_to_draft");
        Whole(TopIn($"{choiceGate} AND {choice} IN ('approve', 'reject', 'defer')", "request_id"), required: true, min: 1, forChoice);
        Text(TopIn($"{choiceGate} AND {choice} = 'back_to_draft'", "subject"), required: true, max: 128, missingFor: forChoice);
    }

    private void BugFound()
    {
        Whole(Top("bug_found", "count"), required: true, min: 0);
        var bugs = Top("bug_found", "bugs");
        IsArray(bugs, required: true);
        Rule(
            $"{bugs.Gate} AND {bugs.Type} = 'array' AND json_type({report}, '$.detail.count') = 'integer' "
            + $"AND json_array_length({report}, '$.detail.bugs') <> json_extract({report}, '$.detail.count')",
            bugs.Field,
            $"'''detail.bugs'' must have exactly ''detail.count'' (' || json_extract({report}, '$.detail.count') || ') entries'");
        ElementsAreObjects(bugs, "bugs");
        var id = Element(bugs, "bugs", "id");
        Text(id, required: true, max: 64);
        Text(Element(bugs, "bugs", "description"), required: true, max: 500, nonBlank: false);
        Text(Element(bugs, "bugs", "test"), required: false, max: 256);

        // 018 FR-005: Floyd's triage of the bug, optional: 1 high, 2 medium, 3 low.
        var priority = Element(bugs, "bugs", "priority");
        Rule(
            $"{priority.Gate} AND {priority.Type} IS NOT NULL AND ({priority.Type} <> 'integer' OR {priority.Value} NOT BETWEEN 1 AND 3)",
            priority.Field,
            Must(priority, "must be 1, 2 or 3"),
            priority.From,
            priority.Sub);
        Rule(
            $"{id.Gate} AND {id.Type} = 'text' AND EXISTS (SELECT 1 FROM json_each({report}, '$.detail.bugs') AS f "
            + $"WHERE f.key < e.key AND f.type = 'object' AND json_extract(f.value, '$.id') = {id.Value})",
            id.Field,
            $"'duplicate bug id ''' || {id.Value} || ''''",
            id.From,
            id.Sub);
    }

    private void DetailRequired(params string[] kinds) =>
        Rule(
            $"{Version2} AND {Kind} IN ({Quoted(kinds)}) AND json_type({report}, '$.detail') IS NULL",
            Literal("detail"),
            $"'required field ''detail'' is missing for kind ''' || {Kind} || ''''");

    /// <summary>A key of the detail object.</summary>
    private Key Top(string kind, string name) => TopIn(Of(kind), name);

    private Key TopIn(string gate, string name) => new(
        gate,
        $"json_type({report}, '$.detail.{name}')",
        $"json_extract({report}, '$.detail.{name}')",
        Literal($"detail.{name}"),
        string.Empty,
        "0");

    /// <summary>A key of each object in the detail array <paramref name="array"/>.</summary>
    private Key Element(Key array, string arrayName, string name) => new(
        $"{array.Gate} AND {array.Type} = 'array' AND e.type = 'object'",
        $"json_type(e.value, '$.{name}')",
        $"json_extract(e.value, '$.{name}')",
        $"'detail.{arrayName}[' || e.key || '].{name}'",
        $"FROM json_each({report}, '$.detail.{arrayName}') AS e",
        "e.key");

    private void ElementsAreObjects(Key array, string arrayName) =>
        Rule(
            $"{array.Gate} AND {array.Type} = 'array' AND e.type <> 'object'",
            $"'detail.{arrayName}[' || e.key || ']'",
            $"'''detail.{arrayName}[' || e.key || ']'' must be an object'",
            $"FROM json_each({report}, '$.detail.{arrayName}') AS e",
            "e.key");

    /// <summary>When <paramref name="required"/>, the rule that the key is present (named for <paramref name="missingFor"/>, else the kind).</summary>
    private void Required(Key key, bool required, string? missingFor)
    {
        if (!required)
        {
            return;
        }

        var what = missingFor ?? $"'kind ''' || {Kind} || ''''";
        Rule($"{key.Gate} AND {key.Type} IS NULL", key.Field, $"'required field ''' || {key.Field} || ''' is missing for ' || {what}", key.From, key.Sub);
    }

    private void IsString(Key key) =>
        Rule($"{key.Gate} AND {key.Type} <> 'text'", key.Field, Must(key, "must be a string"), key.From, key.Sub);

    private void Text(Key key, bool required, int max, bool nonBlank = true, string? missingFor = null)
    {
        Required(key, required, missingFor);
        IsString(key);
        if (nonBlank)
        {
            Rule($"{key.Gate} AND {key.Type} = 'text' AND trim({key.Value}, ' ' || char(9, 10, 13)) = ''", key.Field, Must(key, "must not be blank"), key.From, key.Sub);
        }

        Rule($"{key.Gate} AND {key.Type} = 'text' AND length({key.Value}) > {max}", key.Field, Must(key, $"must be at most {max} characters"), key.From, key.Sub);
    }

    private void Whole(Key key, bool required, int min, string? missingFor = null)
    {
        Required(key, required, missingFor);
        var text = min == 0 ? "must be a whole number of 0 or more" : $"must be a whole number greater than {min - 1}";
        Rule($"{key.Gate} AND {key.Type} IS NOT NULL AND ({key.Type} <> 'integer' OR {key.Value} < {min})", key.Field, Must(key, text), key.From, key.Sub);
    }

    private void Enum(Key key, bool required, string? missingFor, params string[] values)
    {
        Required(key, required, missingFor);
        IsString(key);
        Rule(
            $"{key.Gate} AND {key.Type} = 'text' AND {key.Value} NOT IN ({Quoted(values)})",
            key.Field,
            $"'unknown value ''' || {key.Value} || ''' for ''' || {key.Field} || '''; allowed: {string.Join(", ", values)}'",
            key.From,
            key.Sub);
    }

    private void IsArray(Key key, bool required, string? missingFor = null)
    {
        Required(key, required, missingFor);
        Rule($"{key.Gate} AND {key.Type} <> 'array'", key.Field, Must(key, "must be an array"), key.From, key.Sub);
    }

    private static string Must(Key key, string text) => $"'''' || {key.Field} || ''' {text}'";

    private void Rule(string where, string field, string message, string from = "", string sub = "0") =>
        selects.Add($"SELECT {++order} AS ord, {sub} AS sub, {field} AS field, {message} AS message {from} WHERE {where}");

    /// <summary>SQL expressions for one key: when its rules apply, its JSON type, its value and its field name.</summary>
    private sealed record Key(string Gate, string Type, string Value, string Field, string From, string Sub);
}
