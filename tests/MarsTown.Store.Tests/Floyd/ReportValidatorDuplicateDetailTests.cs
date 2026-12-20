namespace MarsTown.Store.Tests.Floyd;

public sealed class ReportValidatorDuplicateDetailTests
{
    [Fact]
    public void Duplicate_status_property_in_detail_is_rejected()
    {
        const string report = """
            {"template_version":1,"actor":"agent","agent":"Scrooge","kind":"spec_status","feature":"002-colony-store","detail":{"status":"Draft","status":"Planned"}}
            """;

        var result = ReportValidator.Validate(report);

        Assert.False(result.IsValid);
        Assert.Contains(result.Reasons, r => r.Message.Contains("duplicate field", StringComparison.Ordinal));
    }
}
