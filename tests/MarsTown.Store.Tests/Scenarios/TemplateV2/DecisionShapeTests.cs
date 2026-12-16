using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.TemplateV2;

/// <summary>Contract 4.10: decision shapes chosen by the first of refused, choice, type, approval, state.</summary>
public sealed class DecisionShapeTests
{
    [Theory]
    [MemberData(nameof(V2Cases.DecisionShapesRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_shape_is_rejected_naming_the_key(string name, string report, string field, string message) =>
        V2Run.RejectedByValidator(name, report, field, message);

    [Theory]
    [MemberData(nameof(V2Cases.DecisionShapesAccepted), MemberType = typeof(V2Cases))]
    public void A_valid_shape_is_stored_by_both_paths_and_only_the_first_shape_key_counts(string name, string report) =>
        V2Run.AcceptedByBoth(name, report);
}
