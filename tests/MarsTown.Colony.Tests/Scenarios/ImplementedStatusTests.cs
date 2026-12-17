using MarsTown.Colony.Model;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T058 (research R2, amended 2026-12-16): <c>Implemented</c> is a synonym of Built.</summary>
public sealed class ImplementedStatusTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: false);

    public ImplementedStatusTests()
    {
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        fixture.WriteFile("specs/002-b/spec.md", "# Feature Specification: B\n\n**Status**: Built (2026-12-16)\n");
        fixture.WriteFile("specs/003-c/spec.md", "# Feature Specification: C\n\n**Status**: Implemented (2026-11-02)\n");
    }

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Built_and_Implemented_are_Planned_with_no_warning_and_the_text_verbatim()
    {
        var colony = ColonyOpener.Open(fixture.Folder, store: null);

        Assert.Equal(
            [("001-a", FeatureStatus.Draft, "Draft"), ("002-b", FeatureStatus.Planned, "Built (2026-12-16)"), ("003-c", FeatureStatus.Planned, "Implemented (2026-11-02)")],
            colony.Features.Select(f => (f.Id, f.Status, f.StatusText)));
        Assert.DoesNotContain(colony.Warnings, w => w.Code is "status-unrecognized" or "status-missing");
    }
}
