using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>Feature 006 decision (2026-12-16): a later feature's row is handled by its registered handler.</summary>
public sealed class ActionHandlerTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);
    private readonly ColonyStore store;
    private readonly List<ActionRequest> handled = [];

    public ActionHandlerTests()
    {
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        store = new ColonyStore(RepositoryLocator.Locate(fixture.Folder), new TestClock());
    }

    public void Dispose() => fixture.Dispose();

    private ActionService Service(bool withHandler)
    {
        var table = PermissionTable.Default;
        table.Register("reject-merge", [Actor.Commander], "feature 6");
        return new ActionService(table, fixture.Folder, new StoreReader(store), new StoreWriter(store), new TestClock())
        {
            Handlers = withHandler
                ? new Dictionary<string, Func<ActionRequest, ActionResult>>
                {
                    ["reject-merge"] = r =>
                    {
                        handled.Add(r);
                        return new ActionResult("needs_confirmation", r.Action, r.Actor, r.Feature, "reject the merge of b?");
                    },
                }
                : null,
        };
    }

    [Fact]
    public void An_allowed_actor_reaches_the_handler_with_the_whole_input_and_gets_its_answer()
    {
        var input = new JsonObject { ["action"] = "reject-merge", ["actor"] = "commander", ["request_id"] = 7 };

        var result = Service(withHandler: true).Act(new ActionRequest("reject-merge", "commander", Input: input));

        var request = Assert.Single(handled);
        Assert.Equal(7, request.Input!["request_id"]!.GetValue<int>());
        JsonAssertions.Equal("""{"status":"needs_confirmation","action":"reject-merge","reason":"reject the merge of b?"}""", result.ToJson());
    }

    [Fact]
    public void A_refused_actor_never_reaches_the_handler()
    {
        var result = Service(withHandler: true).Act(new ActionRequest("reject-merge", "agent"));

        Assert.Equal(ActionResult.Refused, result.Status);
        Assert.Empty(handled);
    }

    [Fact]
    public void Without_a_handler_the_row_stays_unavailable()
    {
        var result = Service(withHandler: false).Act(new ActionRequest("reject-merge", "commander"));

        Assert.Equal(ActionResult.Unavailable, result.Status);
    }
}
