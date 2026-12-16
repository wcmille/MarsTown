using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints.TemplateV2;

/// <summary>Contract 4.5 to 4.7 and decision shape 2 on the direct-insert path (FR-013).</summary>
public sealed class ConversationInsertTests
{
    [Theory]
    [MemberData(nameof(V2Cases.ConversationRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_conversation_report_is_rejected_by_the_database(string name, string report, string field, string message) =>
        V2Run.RejectedByTrigger(name, report, field, message);
}
