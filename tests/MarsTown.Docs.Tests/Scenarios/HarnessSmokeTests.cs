using MarsTown.Docs.Tests.Harness;

namespace MarsTown.Docs.Tests.Scenarios;

public sealed class HarnessSmokeTests
{
    [Fact]
    public void Fixture_builder_writes_each_file_at_its_relative_path()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/index.md"] = "# Index",
            ["wiki/a/b.md"] = "deep",
        });

        Assert.Equal(["wiki/a/b.md", "wiki/index.md"], folder.Files());
        Assert.Equal("deep", folder.Read("wiki/a/b.md"));
    }

    [Fact]
    public void File_steps_add_edit_and_remove_files_and_touch_sets_every_time()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string> { ["wiki/index.md"] = "one" });
        var steps = new StepRunner(folder);
        var time = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);

        ScenarioAssert.Output(0, [], steps.Add("wiki/new.md", "new"));
        ScenarioAssert.Output(0, [], steps.Edit("wiki/index.md", "two"));
        ScenarioAssert.Output(0, [], steps.Remove("wiki/new.md"));
        ScenarioAssert.Output(0, [], steps.TouchAllFilesTo(time));

        Assert.Equal(["wiki/index.md"], folder.Files());
        Assert.Equal("two", folder.Read("wiki/index.md"));
        Assert.Equal(time, File.GetLastWriteTimeUtc(folder.FullPath("wiki/index.md")));
        Assert.Throws<InvalidOperationException>(() => steps.Edit("wiki/missing.md", "x"));
    }

    [Fact]
    public void Trivial_scenario_generate_then_check_on_an_empty_docs_folder_passes()
    {
        using var folder = new FixtureFolder();
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(0, [], steps.Generate());
        ScenarioAssert.Output(0, [], steps.Check());
    }
}
