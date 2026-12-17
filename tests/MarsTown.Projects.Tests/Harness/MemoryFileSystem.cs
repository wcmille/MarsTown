using System.Text;

namespace MarsTown.Projects.Tests.Harness;

/// <summary>
/// An in-memory <see cref="IProjectFileSystem"/> that records every operation, can fail one on purpose
/// (<see cref="FailWhen"/>) and can run code just before one (<see cref="Before"/>), to interleave two writers.
/// Paths compare ignoring case, as on Windows. A write needs its folder to exist, as on disk.
/// </summary>
public sealed class MemoryFileSystem : IProjectFileSystem
{
    private readonly Dictionary<string, byte[]> files = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> versions = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> directories = new(StringComparer.OrdinalIgnoreCase);
    private int clock;

    /// <summary>Every operation in order, as (operation, path): read, write, move, copy, mkdir, delete, rmdir.</summary>
    public List<(string Op, string Path)> Log { get; } = [];

    /// <summary>When it answers true for (operation, path) the operation throws an <see cref="IOException"/>.</summary>
    public Func<string, string, bool> FailWhen { get; set; } = (_, _) => false;

    /// <summary>Runs before each operation, with (operation, path).</summary>
    public Action<string, string>? Before { get; set; }

    public IEnumerable<string> Files => files.Keys;

    public IEnumerable<string> Directories => directories;

    /// <summary>The paths written, moved to, copied to or deleted: everything that changed a file.</summary>
    public IEnumerable<string> Changed => Log.Where(e => e.Op is "write" or "move" or "copy" or "delete").Select(e => e.Path);

    public void AddFile(string path, string text) => AddFile(path, Encoding.UTF8.GetBytes(text));

    public void AddFile(string path, byte[] content)
    {
        AddDirectory(Path.GetDirectoryName(Normal(path))!);
        Put(path, content);
    }

    public void AddDirectory(string path)
    {
        for (var p = Normal(path); p is not null; p = Path.GetDirectoryName(p))
        {
            directories.Add(p);
        }
    }

    public string Text(string path) => Encoding.UTF8.GetString(files[Normal(path)]);

    /// <summary>A file's bytes without logging a read (for the tests' own checks).</summary>
    public byte[] ReadAllBytesQuietly(string path) => [.. files[Normal(path)]];

    /// <summary>A stand-in for a file's timestamp: it changes on every write.</summary>
    public int VersionOf(string path) => versions[Normal(path)];

    public bool FileExists(string path) => files.ContainsKey(Normal(path));

    public bool DirectoryExists(string path) => directories.Contains(Normal(path));

    public long FileLength(string path)
    {
        Do("length", path);
        return Content(path).Length;
    }

    public byte[] ReadAllBytes(string path)
    {
        Do("read", path);
        return [.. Content(path)];
    }

    public void WriteAllBytes(string path, byte[] content)
    {
        Do("write", path);
        RequireFolderOf(path);
        Put(path, [.. content]);
    }

    public void Move(string source, string target, bool overwrite)
    {
        Do("move", target);
        var content = Content(source);
        RequireFolderOf(target);
        if (!overwrite && FileExists(target))
        {
            throw new IOException($"the file '{target}' already exists");
        }

        files.Remove(Normal(source));
        Put(target, content);
    }

    public void Copy(string source, string target, bool overwrite)
    {
        Do("copy", target);
        var content = Content(source);
        RequireFolderOf(target);
        if (!overwrite && FileExists(target))
        {
            throw new IOException($"the file '{target}' already exists");
        }

        Put(target, [.. content]);
    }

    public void CreateDirectory(string path)
    {
        Do("mkdir", path);
        AddDirectory(path);
    }

    public void DeleteFile(string path)
    {
        Do("delete", path);
        files.Remove(Normal(path));
    }

    public void DeleteEmptyDirectory(string path)
    {
        Do("rmdir", path);
        if (!IsDirectoryEmpty(path))
        {
            throw new IOException($"the folder '{path}' is not empty");
        }

        directories.Remove(Normal(path));
    }

    public bool IsDirectoryEmpty(string path)
    {
        var prefix = Normal(path) + Path.DirectorySeparatorChar;
        return !files.Keys.Concat(directories).Any(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Folders that answer true to <see cref="IsReparsePoint"/>.</summary>
    public HashSet<string> ReparsePoints { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> ChildDirectories(string path)
    {
        Do("list", path);
        if (!DirectoryExists(path))
        {
            throw new DirectoryNotFoundException($"no folder '{path}'");
        }

        var parent = Normal(path);
        return [.. directories.Where(d => string.Equals(Path.GetDirectoryName(d), parent, StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal)];
    }

    public bool IsReparsePoint(string path)
    {
        Do("attributes", path);
        return ReparsePoints.Contains(Normal(path));
    }

    public byte[] ReadPrefix(string path, int count)
    {
        Do("read", path);
        return [.. Content(path).Take(count)];
    }

    private static string Normal(string path) => path.Replace('/', '\\').TrimEnd('\\');

    private void Do(string op, string path)
    {
        Before?.Invoke(op, path);
        Log.Add((op, Normal(path)));
        if (FailWhen(op, Normal(path)))
        {
            throw new IOException($"injected failure: {op} {path}");
        }
    }

    private byte[] Content(string path) =>
        files.TryGetValue(Normal(path), out var content) ? content : throw new FileNotFoundException($"no file '{path}'", path);

    private void RequireFolderOf(string path)
    {
        if (!DirectoryExists(Path.GetDirectoryName(Normal(path))!))
        {
            throw new DirectoryNotFoundException($"no folder for '{path}'");
        }
    }

    private void Put(string path, byte[] content)
    {
        files[Normal(path)] = content;
        versions[Normal(path)] = ++clock;
    }
}
