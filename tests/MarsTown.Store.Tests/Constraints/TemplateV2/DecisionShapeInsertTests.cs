using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints.TemplateV2;

/// <summary>Contract 4.10 on the direct-insert path (FR-013).</summary>
public sealed class DecisionShapeInsertTests
{
    [Theory]
    [MemberData(nameof(V2Cases.DecisionShapesRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_shape_is_rejected_by_the_database(string name, string report, string field, string message) =>
        V2Run.RejectedByTrigger(name, report, field, message);
}
