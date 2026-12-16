using MarsTown.Aliens.Tests.Harness;
using MarsTown.Farm;
using MarsTown.Farm.Runners;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>
/// T015 (research R5, A9): the name 008's TrxParser gives a test is the name Floyd reports, so a game result moves
/// the alien Floyd reported for it.
/// </summary>
public sealed class TestNameTests
{
    private const string Trx = """
        <?xml version="1.0" encoding="utf-8"?>
        <TestRun id="1" name="run" xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testId="a" testName="MarsTown.Demo.Tests.Scenarios.FooTests.Bar_is_counted" outcome="Failed" />
            <UnitTestResult testId="b" testName="MarsTown.Demo.Tests.Scenarios.FooTests.Baz_is_kept" outcome="Passed" />
          </Results>
        </TestRun>
        """;

    [Fact]
    public void A_red_result_named_by_the_trx_parser_wounds_the_alien_Floyd_reported_with_the_full_test_name()
    {
        var run = TrxParser.Parse(Trx);
        var events = new EventScript();
        events.Add(Reports.BugFound(new Bug("B1", "counts twice", "MarsTown.Demo.Tests.Scenarios.FooTests.Bar_is_counted")));

        events.Add(Reports.GameResults(1, [.. run.Tests.Select(t => new Result(t.Name, t.Outcome == TestColor.Red ? "red" : "green"))]));

        var alien = Assert.Single(events.Project().Aliens);
        Assert.Equal(AlienState.Wounded, alien.State);
        Assert.Equal(AlienSource.FloydReport, alien.Source);
    }

    [Fact]
    public void The_parser_gives_the_full_name_Namespace_Class_Method()
    {
        Assert.Contains(TrxParser.Parse(Trx).Tests, t => t.Name == "MarsTown.Demo.Tests.Scenarios.FooTests.Bar_is_counted");
    }
}
