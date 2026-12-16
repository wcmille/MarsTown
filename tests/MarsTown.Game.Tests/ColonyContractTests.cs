using MarsTown.Colony;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>Task T039: the scene reads 003's real colony JSON (contracts/colony-input.md re-checked against 003's output).</summary>
public sealed class ColonyContractTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-contract-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_reader_takes_features_agents_and_warnings_from_the_models_own_json()
    {
        Write("specs/004-map-ui-shell/spec.md", "# Feature Specification: Map\n\n**Status**: Planned (2026-12-16)\n");
        Write("specs/004-map-ui-shell/plan.md", "# Plan\n");
        Write("specs/004-map-ui-shell/tasks.md", "- [x] T001 one\n- [x] T002 two\n- [ ] T003 three\n- [ ] T004 four\n");
        Write(".claude/agents/hodor.md", "---\nname: hodor\ndescription: builds\n---\nYou are Hodor.\n");

        var json = ColonyJson.Write(ColonyOpener.Open(folder, store: null));
        var view = ColonyReader.Read(json);

        var feature = Assert.Single(view.Features);
        Assert.Equal(("004-map-ui-shell", 4, 2, 2, false), (feature.Id, feature.Number, feature.TasksDone, feature.TasksRemaining, feature.PlaceholderHeight));
        Assert.Equal(0.5, feature.Progress, 3);
        var agent = Assert.Single(view.Agents);
        Assert.Equal("Hodor", agent.Name);
        Assert.NotNull(agent.House);
        // Outside a git repository 003 says so instead of store-missing (difference recorded in colony-input.md).
        Assert.Contains(view.Warnings, w => w.Code == "not-a-git-repository");
        Assert.Contains("building", view.ObjectKinds);
        Assert.Contains("data-core", view.ObjectKinds);
        Assert.Null(view.Refusal);
    }

    private void Write(string relative, string text)
    {
        var path = Path.Combine(folder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
