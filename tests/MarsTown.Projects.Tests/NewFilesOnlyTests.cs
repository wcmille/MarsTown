using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>
/// T049 (FR-031, US8 sc.1 to sc.5, SC-011, SC-012, D3): a repository shaped like the first real target (its own
/// agents and characters, <c>dev_tools</c> ignored, no store, <c>Implemented</c> statuses) gets new files only.
/// The variant with an existing <c>.claude/settings.local.json</c> is held with P13 for D18.
/// </summary>
public sealed class NewFilesOnlyTests
{
    private static readonly string[] Agents =
        ["picard", "hodor", "floyd", "carol", "scrooge", "xavier", "wright", "data", "riker", "troi", "worf"];

    private readonly ProjectFixture f = new();
    private readonly Dictionary<string, (string Text, int Version)> existing = new(StringComparer.OrdinalIgnoreCase);

    public NewFilesOnlyTests()
    {
        foreach (var agent in Agents)
        {
            f.Fs.AddFile(ProjectFixture.P($".claude/agents/{agent}.md"), $"---\nname: {agent}\n---\n\nThe project's own {agent}.\n");
        }

        f.Fs.AddFile(ProjectFixture.P("docs/Characters.md"), "# Characters\n\nThe project's own table.\n");
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), "bin/\nobj/\ndev_tools\n");
        f.Fs.AddFile(ProjectFixture.P("specs/002-b/spec.md"), "# Feature Specification: B\n\n**Status**: Implemented\n");
        foreach (var file in f.Fs.Files)
        {
            existing[file] = (f.Fs.Text(file), f.Fs.VersionOf(file));
        }
    }

    [Fact]
    public void Every_existing_file_is_unchanged_and_never_opened_for_writing()
    {
        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.All(existing, e =>
        {
            Assert.Equal(e.Value.Text, f.Fs.Text(e.Key));
            Assert.Equal(e.Value.Version, f.Fs.VersionOf(e.Key));
        });
        Assert.DoesNotContain(f.Fs.Changed, existing.ContainsKey);
        Assert.DoesNotContain(f.Fs.Log.Where(e => e.Op == "write").Select(e => e.Path), existing.ContainsKey);
    }

    [Fact]
    public void The_results_are_skipped_for_the_projects_own_files_created_for_the_new_ones_and_no_needs_manual_with_dev_tools_ignored()
    {
        var report = f.Apply();

        var results = report.Items.Select(i => (i.Result, i.Id, i.Target, i.Detail)).ToList();
        Assert.Contains(("skipped", "P1", ".claude/agents/picard.md", "exists"), results);
        Assert.Contains(("skipped", "P16", ".claude/agents/floyd.md", "exists"), results);
        Assert.Contains(("skipped", "P17", ".claude/agents/carol.md", "exists"), results);
        Assert.Contains(("skipped", "P18", ".claude/agents/scrooge.md", "exists"), results);
        Assert.Contains(("skipped", "P19", ".claude/agents/hodor.md", "exists"), results);
        Assert.Contains(("skipped", "P20", ".claude/agents/xavier.md", "exists"), results);
        Assert.Contains(("skipped", "P21", ".claude/agents/wright.md", "exists"), results);
        Assert.Contains(("skipped", "P2", "docs/Characters.md", "exists"), results);
        Assert.All(report.Items.Where(i => i.Id is "P3" or "P4" or "P5" or "P6" or "P11" or "P9" or "P22" or "P23" or "P24"), i => Assert.Equal("created", i.Result));
        Assert.Equal([("skipped", "P7", ".gitignore", "ignored")], results.Where(r => r.Id == "P7"));
        Assert.DoesNotContain(results, r => r.Result == "needs-manual");
    }

    [Fact]
    public void A_second_run_writes_nothing_and_skips_every_item()
    {
        f.Apply();
        f.Fs.Log.Clear();

        var report = f.Apply();

        Assert.Empty(f.Fs.Changed);
        Assert.DoesNotContain(f.Fs.Log, e => e.Op is "write" or "mkdir");
        Assert.All(report.Items, i => Assert.Equal(i.Id == "P7" && i.Detail!.StartsWith("add", StringComparison.Ordinal) ? "needs-manual" : "skipped", i.Result));
    }

    [Fact]
    public void The_check_view_writes_nothing_and_prints_would_results()
    {
        var plan = f.Plan();

        Assert.DoesNotContain(f.Fs.Log, e => e.Op is "write" or "mkdir" or "move" or "copy" or "delete");
        Assert.All(plan.Items, i => Assert.Contains(i.PlanResult, new[] { "would-create", "would-skip", "would-need-manual" }));
        Assert.Contains("would-create P5 .marstown/tools/marstown.ps1", plan.Items.Select(i => i.Line(plan: true)).Select(l => string.Join(' ', l.Split(' ').Take(3))));
    }

    [Fact]
    public void Every_result_is_one_of_the_four_words()
    {
        var created = f.Apply();
        f.Fs.FailWhen = (op, p) => op == "move" && p.EndsWith("log-quota.ps1", StringComparison.OrdinalIgnoreCase);
        f.Fs.DeleteFile(ProjectFixture.P(".marstown/tools/log-quota.ps1"));
        var failed = f.Apply();

        Assert.All(created.Items.Concat(failed.Items), i => Assert.Contains(i.Result, new[] { "created", "skipped", "needs-manual", "failed" }));
        Assert.Contains(failed.Items, i => i.Result == "failed");
    }
}
