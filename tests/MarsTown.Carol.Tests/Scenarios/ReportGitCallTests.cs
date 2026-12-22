using MarsTown.Carol.Tests.Doubles;
using MarsTown.Cli;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>
/// Performance: every agent report and every hook run starts <c>marstown report</c>, which finds its repository
/// through git. The shim git counts the processes it starts.
/// </summary>
[Collection(GitShimCollection.Name)]
public sealed class ReportGitCallTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void A_report_starts_one_git_process()
    {
        const string report = """{"template_version":2,"actor":"agent","agent":"floyd","kind":"started","message":"m"}""";
        using var shim = GitShim.Install();
        using var input = new StringReader(report);
        using var output = new StringWriter();

        var exit = MarsTownCommand.Run(["report"], input, output, repo.MainPath, new TestClock());

        Assert.Equal(0, exit);
        Assert.Single(shim.Calls);
    }
}
