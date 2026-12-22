using MarsTown.Desk.Beacons;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>Each beacon kind declares the commander's actions on its selected items (006 FR-003, FR-007): verb and label in button order.</summary>
public sealed class BeaconActionsTests
{
    private static IReadOnlyList<(string, string)> Declared(IBeaconKind kind) => [.. kind.Actions.Select(a => (a.Verb, a.Label))];

    [Fact]
    public void A_draft_spec_can_be_marked_planned()
    {
        Assert.Equal([("mark-planned", "Mark Planned")], Declared(new DraftSpecBeacon()));
    }

    [Fact]
    public void A_merge_can_be_approved_rejected_or_deferred()
    {
        Assert.Equal([("approve", "Approve"), ("reject", "Reject"), ("defer", "Defer")], Declared(new MergeBeacon()));
    }

    [Fact]
    public void A_question_has_no_action_on_the_desk()
    {
        Assert.Empty(Declared(new QuestionBeacon()));
    }
}
