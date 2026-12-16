using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>What a deriver sees after the script has been played.</summary>
public sealed record ScenarioContext(ColonyFixture Fixture, FakeStore Store, TestClock Clock)
{
    public string Folder => Fixture.Folder;
}

/// <summary>The outcome of one scenario: the derived JSON and the differences from the expected colony.</summary>
public sealed record ScenarioResult(string Name, string Derived, IReadOnlyList<string> Differences)
{
    public bool Passed => Differences.Count == 0;

    /// <summary>The failure text: scenario name, then one line per difference.</summary>
    public string Message =>
        Passed ? $"scenario {Name}: passed" : $"scenario {Name}: {Differences.Count} difference(s)\n{string.Join('\n', Differences)}";
}

/// <summary>
/// Loads <c>Scenarios/&lt;name&gt;.scenario.json</c>, builds its fixture in a temp folder, plays its script and
/// compares the derived colony with the expected one (US6, FR-017).
/// </summary>
/// <remarks>
/// Scenario file: <c>fixture</c> (<c>git</c>, default true; <c>files</c>, a map of relative path to text or to an
/// array of lines joined with LF, committed as the first commit), <c>script</c> (steps, played in order) and
/// <c>expected</c> (the colony). Steps: <c>write-file</c>, <c>commit</c>, <c>add-worktree</c>, <c>add-branch</c>,
/// <c>set-clock</c>, <c>report</c>. The steps <c>act</c> and <c>sync</c> come with 003 T025 to T029.
/// </remarks>
public static class ScenarioRunner
{
    private static readonly Dictionary<string, Action<ScenarioContext, JsonObject>> Steps = new(StringComparer.Ordinal)
    {
        ["write-file"] = (c, s) => c.Fixture.WriteFile(Text(s, "path"), Content(s), Optional(s, "worktree")),
        ["commit"] = (c, s) => c.Fixture.Commit(Optional(s, "message") ?? "scenario", Optional(s, "worktree"), Optional(s, "author")),
        ["add-worktree"] = (c, s) => c.Fixture.AddWorktree(Text(s, "name"), Text(s, "branch")),
        ["add-branch"] = (c, s) => c.Fixture.AddBranch(Text(s, "name"), Optional(s, "from")),
        ["set-clock"] = (c, s) => c.Clock.UtcNow = DateTimeOffset.Parse(Text(s, "at"), System.Globalization.CultureInfo.InvariantCulture),
        ["report"] = (c, s) => c.Store.Report(s["report"]?.AsObject() ?? throw new InvalidOperationException("step 'report' needs a 'report' object"), c.Clock.UtcNow),
    };

    /// <summary>Reads <c>Scenarios/&lt;name&gt;.scenario.json</c> from the test output folder.</summary>
    public static JsonObject Load(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Scenarios", name + ".scenario.json");
        return JsonNode.Parse(File.ReadAllText(path))?.AsObject() ?? throw new InvalidOperationException($"scenario {name} is empty");
    }

    /// <summary>Builds the fixture, plays the script, derives and compares; returns the result without asserting.</summary>
    public static ScenarioResult Check(string name, JsonObject scenario, Func<ScenarioContext, string> derive)
    {
        var fixtureSpec = scenario["fixture"]?.AsObject() ?? [];
        using var fixture = new ColonyFixture(git: fixtureSpec["git"]?.GetValue<bool>() ?? true);
        var context = new ScenarioContext(fixture, new FakeStore { State = StoreStateOf(fixtureSpec) }, new TestClock());
        WriteFixtureFiles(fixture, fixtureSpec);
        foreach (var step in scenario["script"]?.AsArray() ?? [])
        {
            Play(context, step!.AsObject());
        }

        var derived = derive(context);
        var differences = JsonDiff.Differences(scenario["expected"], JsonNode.Parse(derived));
        return new ScenarioResult(name, derived, differences);
    }

    /// <summary>Loads and checks the scenario and fails the test with the differences when it does not match.</summary>
    public static ScenarioResult Run(string name, Func<ScenarioContext, string> derive)
    {
        var result = Check(name, Load(name), derive);
        Assert.True(result.Passed, result.Message);
        return result;
    }

    /// <summary>Runs the scenario through the real model: open the folder, derive, write the colony JSON.</summary>
    public static ScenarioResult Run(string name) => Run(name, DeriveColony);

    /// <summary>The model's own derivation, as the command and the UI use it.</summary>
    public static string DeriveColony(ScenarioContext context) =>
        ColonyJson.Write(ColonyOpener.Open(context.Folder, context.Store));

    private static StoreState StoreStateOf(JsonObject fixtureSpec) => fixtureSpec["store"]?.GetValue<string>() switch
    {
        null or "missing" => StoreState.Missing,
        "empty" => StoreState.Available,
        "newer-version" => StoreState.Unreadable,
        var other => throw new InvalidOperationException($"unknown fixture store '{other}'; known: missing, empty, newer-version"),
    };

    private static void WriteFixtureFiles(ColonyFixture fixture, JsonObject fixtureSpec)
    {
        var files = fixtureSpec["files"]?.AsObject();
        if (files is null)
        {
            return;
        }

        foreach (var (path, content) in files)
        {
            fixture.WriteFile(path, ContentOf(content));
        }

        if (fixture.IsGit)
        {
            fixture.Commit("fixture");
        }
    }

    private static void Play(ScenarioContext context, JsonObject step)
    {
        var name = Text(step, "step");
        if (!Steps.TryGetValue(name, out var play))
        {
            throw new InvalidOperationException($"unknown script step '{name}'; known: {string.Join(", ", Steps.Keys)}");
        }

        play(context, step);
    }

    private static string Content(JsonObject step) =>
        step.ContainsKey("lines") ? ContentOf(step["lines"]) : Text(step, "text");

    private static string ContentOf(JsonNode? content) => content switch
    {
        JsonArray lines => string.Join('\n', lines.Select(l => l!.GetValue<string>())) + "\n",
        JsonValue text => text.GetValue<string>(),
        _ => throw new InvalidOperationException("file content must be a string or an array of lines"),
    };

    private static string Text(JsonObject step, string key) =>
        Optional(step, key) ?? throw new InvalidOperationException($"script step needs '{key}': {step.ToJsonString()}");

    private static string? Optional(JsonObject step, string key) => step[key]?.GetValue<string>();
}
