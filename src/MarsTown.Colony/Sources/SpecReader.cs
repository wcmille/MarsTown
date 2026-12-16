namespace MarsTown.Colony.Sources;

/// <summary>Reads the <c>specs/*/</c> folders of the opened folder.</summary>
public static class SpecReader
{
    public static IReadOnlyList<SpecFolder> ReadAll(string folder)
    {
        var specs = Path.Combine(folder, "specs");
        return
        [
            .. Directory.EnumerateDirectories(specs)
                .Select(dir => new SpecFolder(
                    Path.GetFileName(dir),
                    ReadIfPresent(Path.Combine(dir, "spec.md")),
                    File.Exists(Path.Combine(dir, "plan.md")),
                    ReadIfPresent(Path.Combine(dir, "tasks.md"))))
                .OrderBy(s => s.Id, StringComparer.Ordinal),
        ];
    }

    private static string? ReadIfPresent(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
}
