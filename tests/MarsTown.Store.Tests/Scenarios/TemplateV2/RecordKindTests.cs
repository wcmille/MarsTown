using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.TemplateV2;

/// <summary>Contract 4.2, 4.3, 4.8: test_result, alien_closed, suggestion, finding, resolved.</summary>
public sealed class RecordKindTests
{
    [Theory]
    [MemberData(nameof(V2Cases.RecordKindsRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_record_is_rejected_naming_the_key(string name, string report, string field, string message) =>
        V2Run.RejectedByValidator(name, report, field, message);

    [Theory]
    [MemberData(nameof(V2Cases.RecordKindsAccepted), MemberType = typeof(V2Cases))]
    public void A_valid_record_is_stored_by_both_paths(string name, string report) =>
        V2Run.AcceptedByBoth(name, report);
}
