using System.Diagnostics;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T035, SC-001: a 14-spec, 7-agent project derives in under a second after one warm-up derive.</summary>
public sealed class PerformanceTests
{
    [Fact]
    [Trait("Category", "Slow")]
    public void A_14_spec_7_agent_project_derives_in_under_one_second()
    {
        using var fixture = new ColonyFixture(git: true);
        for (var i = 1; i <= 14; i++)
        {
            fixture.WriteFile($"specs/{i:000}-feature-{i}/spec.md", $"# Feature Specification: Feature {i}\n\n**Status**: Draft\n");
            fixture.WriteFile($"specs/{i:000}-feature-{i}/plan.md", "# Plan\n");
            fixture.WriteFile($"specs/{i:000}-feature-{i}/tasks.md", string.Join('\n', Enumerable.Range(1, 40).Select(t => $"- [{(t % 3 == 0 ? 'x' : ' ')}] T{t:000} task")));
        }

        foreach (var agent in new[] { "picard", "hodor", "wright", "floyd", "carol", "scrooge", "xavier" })
        {
            fixture.WriteFile($".claude/agents/{agent}.md", $"---\nname: {agent}\n---\n");
        }

        fixture.Commit("fixture");
        ColonyOpener.Open(fixture.Folder, store: null);

        var watch = Stopwatch.StartNew();
        var colony = ColonyOpener.Open(fixture.Folder, store: null);
        watch.Stop();

        Assert.Equal(14, colony.Features.Count);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), $"derive took {watch.Elapsed.TotalMilliseconds} ms");
    }
}
