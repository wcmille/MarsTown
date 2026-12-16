namespace MarsTown.Docs.Tests.Harness;

/// <summary>The exit code and output lines of one step.</summary>
public sealed record StepResult(int ExitCode, IReadOnlyList<string> Lines);

/// <summary>
/// Runs the scenario steps of contracts/scenario-script.md against a fixture folder:
/// add, edit, remove, touch-all-files-to, generate and check. Generate and check call the library.
/// </summary>
public sealed class StepRunner(FixtureFolder folder)
{
    private static readonly StepResult Done = new(0, []);

    public FixtureFolder Folder => folder;

    public StepResult Add(string path, string text)
    {
        if (folder.Exists(path))
        {
            throw new InvalidOperationException($"add: {path} already exists");
        }

        folder.Write(path, text);
        return Done;
    }

    public StepResult Edit(string path, string text)
    {
        if (!folder.Exists(path))
        {
            throw new InvalidOperationException($"edit: {path} does not exist");
        }

        folder.Write(path, text);
        return Done;
    }

    public StepResult Remove(string path)
    {
        if (!folder.Exists(path))
        {
            throw new InvalidOperationException($"remove: {path} does not exist");
        }

        folder.Remove(path);
        return Done;
    }

    public StepResult TouchAllFilesTo(DateTime utc)
    {
        folder.TouchAllFilesTo(utc);
        return Done;
    }

    public StepResult Generate()
    {
        var result = new MirrorGenerator().Generate(folder.Root);
        return new StepResult(0, result.Lines);
    }

    public StepResult Check()
    {
        var result = new MirrorChecker().Check(folder.Root);
        return new StepResult(result.Passed ? 0 : 1, result.Lines);
    }
}
