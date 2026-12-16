using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.TemplateV2;

/// <summary>Contract 4.1, 4.4, 4.9: `bug_found`, `question` and `narration` detail in version 2 (validator path).</summary>
public sealed class DetailOfVersion1KindsTests
{
    [Theory]
    [MemberData(nameof(V2Cases.DetailOfVersion1KindsRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_detail_is_rejected_naming_the_key(string name, string report, string field, string message) =>
        V2Run.RejectedByValidator(name, report, field, message);

    [Theory]
    [MemberData(nameof(V2Cases.DetailOfVersion1KindsAccepted), MemberType = typeof(V2Cases))]
    public void A_valid_detail_is_stored_by_both_paths(string name, string report) =>
        V2Run.AcceptedByBoth(name, report);

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(99)]
    public void A_narration_must_replace_an_earlier_event(long replaces)
    {
        using var s = V2Run.StoreWithOneEvent();
        s.Report("W1", Reports.Make(agent: "Second"));

        var result = s.Report("W1", V2Cases.Make("narration", $$"""{"replaces_event_id":{{replaces}}}""", agent: "Watney", actor: "watney"));

        if (replaces == 2)
        {
            Assert.Equal("stored", (string?)result["status"]);
            return;
        }

        s.Expect(
            $$"""{"status":"rejected","reasons":[{"field":"detail.replaces_event_id","message":"'detail.replaces_event_id' names no earlier event: {{replaces}}"}]}""",
            result);
        Assert.Equal(2, s.EventCount());
    }
}
