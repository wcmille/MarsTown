using MarsTown.Farm.Days;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Bva;

public sealed class RecordedResultsCapTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();

    public void Dispose() => rig.Dispose();

    // Boundary: the cap falls between two results of the same name (a test project built for two target
    // frameworks writes one TRX per framework, so each test appears twice). The event must still carry at most
    // NewDay.MaxRecordedResults results.
    [Fact]
    public async Task The_cap_holds_when_it_falls_between_two_results_of_one_name()
    {
        rig.Tracked = new FakeTrackedTests("A.Tracked");
        var reds = Enumerable.Range(0, 150).SelectMany(i => new[] { new TestOutcome($"N.C.Red{i:D3}", TestColor.Red), new TestOutcome($"N.C.Red{i:D3}", TestColor.Red) });
        rig.Tests.Result = TestRunResult.Ran([new TestOutcome("A.Tracked", TestColor.Red), .. reds]);

        await rig.Commander();

        Assert.InRange(Assert.Single(rig.Events.TestResults).Results.Count, 0, NewDay.MaxRecordedResults);
    }
}
