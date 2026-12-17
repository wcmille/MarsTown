using MarsTown.Colony.Model;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T010: reading a spec folder's status, tasks, stage, number and name (research R2, R3; FR-003, FR-004).</summary>
public sealed class SpecReaderTests
{
    [Theory]
    [InlineData("**Status**: Draft", "Draft", "Draft", null)]
    [InlineData("**Status**: Planned (2026-12-16)", "Planned", "Planned (2026-12-16)", null)]
    [InlineData("**Status**: In progress (2026-12-16)", "Planned", "In progress (2026-12-16)", null)]
    [InlineData("**Status**: Done", "Planned", "Done", null)]
    [InlineData("**Status**: Done (2026-12-16): template v1 and template v2 built", "Planned", "Done (2026-12-16): template v1 and template v2 built", null)]
    [InlineData("**Status**: Built (2026-12-16); owed: developer acceptance", "Planned", "Built (2026-12-16); owed: developer acceptance", null)]
    [InlineData("**Status**: built", "Planned", "built", null)]
    [InlineData("**Status**: in progress (2026-12-16); built T001-T002", "Planned", "in progress (2026-12-16); built T001-T002", null)]
    [InlineData("**Status**: draft", "Draft", "draft", null)]
    [InlineData("**Status**: Builder notes", "Draft", "Builder notes", "status-unrecognized")]
    [InlineData("**Status**: Shelved", "Draft", "Shelved", "status-unrecognized")]
    [InlineData("**Status**:", "Draft", "", "status-unrecognized")]
    [InlineData("**Status**: Implemented", "Planned", "Implemented", null)]
    [InlineData("**Status**: implemented (2026-11-02)", "Planned", "implemented (2026-11-02)", null)]
    [InlineData("**Status**: Implemented; notes", "Planned", "Implemented; notes", null)]
    [InlineData("**Status**: Implementedness", "Draft", "Implementedness", "status-unrecognized")]
    [InlineData("**Status**: Not implemented", "Draft", "Not implemented", "status-unrecognized")]
    public void Status_comes_from_the_first_status_line(string line, string status, string? text, string? warning)
    {
        var spec = $"# Feature Specification: X\r\n\r\n{line}\r\n\r\n**Status**: Planned\r\n";

        Assert.Equal(new StatusLine(status, text, warning), SpecReader.ParseStatus(spec));
    }

    [Fact]
    public void A_spec_with_no_status_line_or_no_spec_file_is_Draft_with_status_missing()
    {
        var missing = new StatusLine(FeatureStatus.Draft, null, "status-missing");

        Assert.Equal(missing, SpecReader.ParseStatus("# Feature Specification: X\n\nStatus: Planned, but not the bold line\n"));
        Assert.Equal(missing, SpecReader.ParseStatus(null));
    }

    [Fact]
    public void Task_lines_are_counted_as_done_and_remaining()
    {
        var tasks = string.Join('\n',
            "# Tasks",
            "- [ ] T001 one",
            "- [x] T002 two",
            "  - [X] T010 indented, capital X",
            "- [ ] not a task: no id",
            "- [x] X001 not a task: wrong id",
            "* [ ] T003 not a task: wrong bullet",
            "Text mentioning - [ ] T004 mid-line is not a task");

        Assert.Equal(new TaskCounts(2, 1), SpecReader.CountTasks(tasks));
    }

    [Fact]
    public void No_tasks_file_and_a_tasks_file_with_no_task_lines_both_count_zero()
    {
        Assert.Equal(new TaskCounts(0, 0), SpecReader.CountTasks(null));
        Assert.Equal(new TaskCounts(0, 0), SpecReader.CountTasks("# Tasks\n\nNone yet.\n"));
    }

    [Fact]
    public void A_very_large_task_count_is_reported_true()
    {
        var tasks = string.Join('\n', Enumerable.Range(1, 5000).Select(i => i % 5 == 0 ? $"- [x] T{i:0000} done" : $"- [ ] T{i:0000} open"));

        Assert.Equal(new TaskCounts(1000, 4000), SpecReader.CountTasks(tasks));
    }

    [Theory]
    [InlineData(false, null, "blueprint")]
    [InlineData(true, null, "hologram")]
    [InlineData(true, "# Tasks\n", "annotated-hologram")]
    [InlineData(true, "- [ ] T001 a\n- [ ] T002 b\n", "annotated-hologram")]
    [InlineData(true, "- [x] T001 a\n- [ ] T002 b\n", "solid")]
    [InlineData(false, "- [x] T001 a\n", "solid")]
    public void Stage_follows_the_artifacts_present(bool hasPlan, string? tasks, string stage) =>
        Assert.Equal(stage, SpecReader.StageOf(new SpecFolder("001-a", "# spec", hasPlan, tasks)));

    [Theory]
    [InlineData("002-colony-store", 2)]
    [InlineData("014-remaining-workplaces", 14)]
    [InlineData("notes", null)]
    [InlineData("12a-mixed", null)]
    [InlineData("-dash-first", null)]
    public void Number_comes_from_the_folder_prefix(string id, int? number) =>
        Assert.Equal(number, SpecReader.NumberOf(id));

    [Theory]
    [InlineData("002-colony-store", "# Feature Specification: Colony Store\r\n", "Colony Store")]
    [InlineData("002-colony-store", "# Something else\n", "colony-store")]
    [InlineData("002-colony-store", null, "colony-store")]
    [InlineData("notes", null, "notes")]
    public void Name_is_the_title_or_the_folder_name_without_its_number(string id, string? text, string name) =>
        Assert.Equal(name, SpecReader.NameOf(new SpecFolder(id, text, false, null)));
}
