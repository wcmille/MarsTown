using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints.TemplateV2;

/// <summary>Contract 4.1, 4.4, 4.9 on the direct-insert path (FR-013).</summary>
public sealed class DetailOfVersion1KindsInsertTests
{
    [Theory]
    [MemberData(nameof(V2Cases.DetailOfVersion1KindsRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_detail_is_rejected_by_the_database(string name, string report, string field, string message) =>
        V2Run.RejectedByTrigger(name, report, field, message);
}
