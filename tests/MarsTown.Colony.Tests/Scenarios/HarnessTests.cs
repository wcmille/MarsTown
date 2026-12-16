using System.Text.Json.Nodes;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US6: the scenario harness itself, run against a stub deriver.</summary>
public sealed class HarnessTests
{
    private const string Sample = "harness-sample";

    /// <summary>Lists what the played fixture holds, so the test sees every step's effect.</summary>
    private static string StubDerive(ScenarioContext context)
    {
        var folder = context.Folder;
        var files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'))
            .Where(f => !f.StartsWith(".git", StringComparison.Ordinal) && !f.EndsWith("notes.txt", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
        var branches = FixtureRepo.Git(folder, "branch", "--format=%(refname:short)")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries).Order(StringComparer.Ordinal);
        var worktrees = context.Fixture.Repo.Worktrees.Keys.Order(StringComparer.Ordinal);
        var w1Author = FixtureRepo.Git(context.Fixture.PathOf("w1"), "log", "-1", "--format=%an");
        var result = new JsonObject
        {
            ["files"] = new JsonArray([.. files.Select(f => (JsonNode)f)]),
            ["branches"] = new JsonArray([.. branches.Select(b => (JsonNode)b)]),
            ["worktrees"] = new JsonArray([.. worktrees.Select(w => (JsonNode)w)]),
            ["w1_author"] = w1Author,
            ["reports"] = new JsonArray([.. context.Store.Reports.Select(r => r.DeepClone())]),
        };
        return result.ToJsonString();
    }

    [Fact]
    public void A_scenario_whose_derived_colony_equals_the_expected_one_passes()
    {
        var result = ScenarioRunner.Run(Sample, StubDerive);

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void A_wrong_expected_value_fails_naming_the_path_the_expected_and_the_actual_value()
    {
        var scenario = ScenarioRunner.Load(Sample);
        scenario["expected"]!["files"]![1] = "specs/009-wrong/spec.md";
        scenario["expected"]!["reports"]![0]!["kind"] = "done";

        var result = ScenarioRunner.Check(Sample, scenario, StubDerive);

        Assert.False(result.Passed);
        Assert.Contains("$.files[1]: expected \"specs/009-wrong/spec.md\", actual \"specs/002-b/spec.md\"", result.Message);
        Assert.Contains("$.reports[0].kind: expected \"done\", actual \"started\"", result.Message);
        Assert.Contains(Sample, result.Message);
    }

    [Fact]
    public void Missing_and_unexpected_properties_and_array_lengths_are_named()
    {
        var differences = JsonDiff.Differences(
            JsonNode.Parse("""{"a":1,"b":[1,2],"c":{"d":null}}"""),
            JsonNode.Parse("""{"a":1,"b":[1],"c":{"e":true}}"""));

        Assert.Equal(
            [
                "$.b: expected 2 items, actual 1",
                "$.b[1]: expected 2, actual missing",
                "$.c.d: expected null, actual missing",
                "$.c.e: expected missing, actual true",
            ],
            differences);
    }

    [Fact]
    public void Running_a_scenario_twice_gives_the_same_derived_output()
    {
        var first = ScenarioRunner.Run(Sample, StubDerive);
        var second = ScenarioRunner.Run(Sample, StubDerive);

        Assert.Equal(first.Derived, second.Derived);
    }

    [Fact]
    public void The_fixture_is_a_temporary_repository_and_the_real_repository_is_unchanged()
    {
        var realRoot = RealRepositoryRoot();
        var statusBefore = FixtureRepo.Git(realRoot, "status", "--porcelain", "--untracked-files=all");
        string? folder = null;

        ScenarioRunner.Run(Sample, context =>
        {
            folder = context.Folder;
            return StubDerive(context);
        });

        Assert.NotNull(folder);
        Assert.StartsWith(Path.GetFullPath(Path.GetTempPath()), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase);
        Assert.False(Directory.Exists(folder), "the fixture folder is removed after the run");
        Assert.Equal(statusBefore, FixtureRepo.Git(realRoot, "status", "--porcelain", "--untracked-files=all"));
    }

    [Fact]
    public void An_unknown_script_step_fails_naming_it()
    {
        var scenario = ScenarioRunner.Load(Sample);
        scenario["script"]!.AsArray().Add(new JsonObject { ["step"] = "teleport" });

        var error = Assert.ThrowsAny<Exception>(() => ScenarioRunner.Check(Sample, scenario, StubDerive));

        Assert.Contains("teleport", error.Message);
    }

    private static string RealRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !(Directory.Exists(Path.Combine(dir.FullName, "specs")) && Path.Exists(Path.Combine(dir.FullName, ".git"))))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repository root not found");
    }
}
