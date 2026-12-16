using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>What a deriver sees after the script has been played.</summary>
public sealed record ScenarioContext(ColonyFixture Fixture, FakeStore Store, TestClock Clock)
{
    /// <summary>The worktree the colony is opened on; null is the fixture's main folder.</summary>
    public string? OpenWorktree { get; init; }

    public string Folder => Fixture.PathOf(OpenWorktree);

    /// <summary>The results of the <c>act</c> steps played so far.</summary>
    public List<ActionResult> Acts { get; } = [];

    /// <summary>The results of the <c>sync</c> steps played so far.</summary>
    public List<SyncResult> Syncs { get; } = [];

    /// <summary>True when the scenario uses feature 002's real store in the fixture repository instead of the fake.</summary>
    public bool RealStore { get; init; }

    /// <summary>The store the model reads: the fake, or the real store of the opened folder's repository.</summary>
    public IStoreReader Reader => RealStore ? new StoreReader(StoreAt(Folder)) : Store;

    /// <summary>The store the model writes: the fake, or the real store, writing as the opened folder's worktree.</summary>
    public IStoreWriter Writer => RealStore ? new StoreWriter(StoreAt(Folder)) : Store;

    /// <summary>The real store as seen from <paramref name="path"/>'s worktree, on the scenario clock.</summary>
    public ColonyStore StoreAt(string path) => new(RepositoryLocator.Locate(path), Clock);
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
/// array of lines joined with LF, committed as the first commit; <c>store</c>, <c>missing</c> (default),
/// <c>empty</c>, <c>newer-version</c>, or <c>real</c> for feature 002's store in the fixture repository), <c>script</c> (steps, played in order), <c>open</c> (optional worktree name
/// to open instead of the main folder) and <c>expected</c> (the colony). Steps: <c>write-file</c>, <c>commit</c>,
/// <c>add-worktree</c>, <c>remove-worktree</c>, <c>delete-worktree-folder</c>, <c>add-branch</c>,
/// <c>rename-branch</c>, <c>merge</c>, <c>set-clock</c>, <c>advance-clock</c>, <c>report</c> (a report's
/// <c>worktree</c> name is stored as that worktree's path), <c>act</c> (<c>action</c>, <c>actor</c>, optional
/// <c>feature</c> and <c>text</c>), <c>sync</c> (the status sync).
/// </remarks>
public static class ScenarioRunner
{
    private static readonly Dictionary<string, Action<ScenarioContext, JsonObject>> Steps = new(StringComparer.Ordinal)
    {
        ["write-file"] = (c, s) => c.Fixture.WriteFile(Text(s, "path"), Content(s), Optional(s, "worktree")),
        ["commit"] = (c, s) => c.Fixture.Commit(Optional(s, "message") ?? "scenario", Optional(s, "worktree"), Optional(s, "author")),
        ["add-worktree"] = (c, s) => c.Fixture.AddWorktree(Text(s, "name"), Text(s, "branch")),
        ["remove-worktree"] = (c, s) => c.Fixture.RemoveWorktree(Text(s, "name")),
        ["delete-worktree-folder"] = (c, s) => c.Fixture.DeleteWorktreeFolder(Text(s, "name")),
        ["add-branch"] = (c, s) => c.Fixture.AddBranch(Text(s, "name"), Optional(s, "from")),
        ["rename-branch"] = (c, s) => c.Fixture.RenameBranch(Text(s, "from"), Text(s, "to")),
        ["merge"] = (c, s) => c.Fixture.Merge(Text(s, "branch")),
        ["set-clock"] = (c, s) => c.Clock.UtcNow = DateTimeOffset.Parse(Text(s, "at"), System.Globalization.CultureInfo.InvariantCulture),
        ["advance-clock"] = (c, s) => c.Clock.Advance(TimeSpan.FromMinutes(double.Parse(
            s["minutes"]?.ToJsonString() ?? throw new InvalidOperationException("step 'advance-clock' needs 'minutes'"),
            System.Globalization.CultureInfo.InvariantCulture))),
        ["report"] = Report,
        ["act"] = Act,
        ["sync"] = (c, _) => c.Syncs.Add(new StatusSync(c.Folder, c.Reader, c.Writer, c.Clock).Run()),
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
        var clock = new TestClock();
        var real = fixtureSpec["store"]?.GetValue<string>() == "real";
        var context = new ScenarioContext(fixture, new FakeStore(clock) { State = real ? StoreState.Missing : StoreStateOf(fixtureSpec) }, clock) { RealStore = real };
        WriteFixtureFiles(fixture, fixtureSpec);
        foreach (var step in scenario["script"]?.AsArray() ?? [])
        {
            Play(context, step!.AsObject());
        }

        var derived = derive(context with { OpenWorktree = scenario["open"]?.GetValue<string>() });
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
        ColonyJson.Write(ColonyOpener.Open(context.Folder, context.Reader));

    /// <summary>A deriver that keeps only the named top-level parts of the colony, for scenarios about one part.</summary>
    public static Func<ScenarioContext, string> DeriveParts(params string[] parts) => context =>
    {
        var colony = JsonNode.Parse(DeriveColony(context))!.AsObject();
        var kept = new JsonObject();
        foreach (var part in parts)
        {
            kept[part] = colony[part]?.DeepClone();
        }

        return kept.ToJsonString();
    };

    /// <summary>Runs an action through the model's <see cref="ActionService"/>, as the <c>act</c> command does.</summary>
    private static void Act(ScenarioContext context, JsonObject step)
    {
        var service = new ActionService(PermissionTable.Default, context.Folder, context.Reader, context.Writer, context.Clock);
        var result = service.Act(new ActionRequest(Text(step, "action"), Text(step, "actor"), Optional(step, "feature"), Optional(step, "text")));
        context.Acts.Add(result);
    }

    private static void Report(ScenarioContext context, JsonObject step)
    {
        var report = (JsonObject)(step["report"]?.DeepClone() ?? throw new InvalidOperationException("step 'report' needs a 'report' object"));
        var worktree = report["worktree"]?.GetValue<string>();
        if (context.RealStore)
        {
            // A real report: template version 1, no harness-only fields, made from the named worktree.
            report.Remove("worktree");
            report["template_version"] ??= 1;
            var result = context.StoreAt(context.Fixture.PathOf(worktree)).Report(report.ToJsonString());
            Assert.True(result is ReportStored, result.ToJson().ToJsonString());
            return;
        }

        if (worktree is not null)
        {
            report["worktree"] = context.Fixture.PathOf(worktree);
        }

        context.Store.Report(report, context.Clock.UtcNow);
    }

    private static StoreState StoreStateOf(JsonObject fixtureSpec) => fixtureSpec["store"]?.GetValue<string>() switch
    {
        null or "missing" => StoreState.Missing,
        "empty" => StoreState.Available,
        "newer-version" => StoreState.Unreadable,
        "real" => StoreState.Missing,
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
