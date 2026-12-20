using MarsTown.Colony;
using MarsTown.Colony.Permissions;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Floyd;

public sealed class BackToDraftRefusedEditTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void Back_to_draft_returns_refused_and_stores_no_events_when_editor_refuses()
    {
        var text = fixture.WriteSpec("004-map", "Planned (2026-12-15)");
        var table = PermissionTable.Default;
        table.Register(DeskPermissions.BackToDraft, [Actor.Commander, Actor.Agent], "feature 6", "only the commander may move a spec back to Draft");
        var desk = new DeskActions(fixture.Folder, fixture.Store, table, fixture.Clock);

        var result = desk.BackToDraft(DeskActor.Agent("Hodor"), "004-map", confirmed: true);

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.Equal(SpecStatusEditor.RefusalReason, result.Reason);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Empty(fixture.Events());
    }
}
