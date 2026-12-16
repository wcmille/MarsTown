using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints.TemplateV2;

/// <summary>Contract 4.2, 4.3, 4.8 on the direct-insert path (FR-013).</summary>
public sealed class RecordKindInsertTests
{
    [Theory]
    [MemberData(nameof(V2Cases.RecordKindsRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_record_is_rejected_by_the_database(string name, string report, string field, string message) =>
        V2Run.RejectedByTrigger(name, report, field, message);
}
