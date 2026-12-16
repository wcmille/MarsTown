using MarsTown.Farm.Runners;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class TrxParserTests
{
    private const string Sample = """
        <?xml version="1.0" encoding="utf-8"?>
        <TestRun id="1" name="run" xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testId="a" testName="Ns.Tests.Passes" outcome="Passed" />
            <UnitTestResult testId="b" testName="Ns.Tests.Fails" outcome="Failed" />
            <UnitTestResult testId="c" testName="Ns.Tests.Skipped" outcome="NotExecuted" />
            <UnitTestResult testId="d" testName="Ns.Tests.Odd" outcome="Inconclusive" />
          </Results>
        </TestRun>
        """;

    [Fact]
    public void Passed_is_green_failed_is_red_and_other_outcomes_are_ignored()
    {
        var result = TrxParser.Parse(Sample);

        Assert.True(result.Readable);
        Assert.Equal(
            [new TestOutcome("Ns.Tests.Fails", TestColor.Red), new TestOutcome("Ns.Tests.Passes", TestColor.Green)],
            result.Tests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<TestRun><Results>")]
    [InlineData("not xml at all")]
    [InlineData("<Other />")]
    public void Empty_invalid_or_foreign_xml_is_unreadable(string? trx)
    {
        var result = TrxParser.Parse(trx);

        Assert.False(result.Readable);
        Assert.Empty(result.Tests);
        Assert.False(string.IsNullOrEmpty(result.Message));
    }
}
