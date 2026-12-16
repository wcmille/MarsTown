namespace MarsTown.Docs.Tests.Harness;

public static class ScenarioAssert
{
    /// <summary>Asserts the exit code and the exact output lines of a step.</summary>
    public static void Output(int expectedExit, IReadOnlyList<string> expectedLines, StepResult actual)
    {
        Assert.Equal(expectedLines, actual.Lines);
        Assert.Equal(expectedExit, actual.ExitCode);
    }
}
