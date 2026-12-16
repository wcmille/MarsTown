namespace MarsTown.Docs.Tests.Harness;

/// <summary>
/// A docs folder in a fresh temp directory, built from a map of relative path to text.
/// Paths use <c>/</c> and are relative to the docs folder (for example <c>wiki/index.md</c>).
/// </summary>
public sealed class FixtureFolder : IDisposable
{
    public FixtureFolder(IReadOnlyDictionary<string, string>? files = null)
    {
        Root = Path.Combine(Path.GetTempPath(), "marstown-tests", "docs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        foreach (var (path, text) in files ?? new Dictionary<string, string>())
        {
            Write(path, text);
        }
    }

    public string Root { get; }

    public string FullPath(string relativePath) =>
        Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));

    public void Write(string relativePath, string text)
    {
        var full = FullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    public string Read(string relativePath) => File.ReadAllText(FullPath(relativePath));

    public byte[] ReadBytes(string relativePath) => File.ReadAllBytes(FullPath(relativePath));

    public bool Exists(string relativePath) => File.Exists(FullPath(relativePath));

    public void Remove(string relativePath) => File.Delete(FullPath(relativePath));

    /// <summary>Every file below the root, as relative paths with <c>/</c>, in ordinal order.</summary>
    public IReadOnlyList<string> Files() =>
        Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Root, f).Replace(Path.DirectorySeparatorChar, '/'))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

    /// <summary>Sets the modification time of every file, as a fresh clone may.</summary>
    public void TouchAllFilesTo(DateTime utc)
    {
        foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(file, utc);
        }
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A file still held by another process; the temp folder is cleaned later.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }
}
