namespace MarsTown.Scene.Tests;

/// <summary>Reads a file from the Fixtures folder copied beside the test assembly.</summary>
public static class Fixture
{
    public static string Text(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
