namespace MarsTown.Projects;

/// <summary>The real disk: the only class of the library that touches <see cref="System.IO"/>.</summary>
public sealed class PhysicalProjectFileSystem : IProjectFileSystem
{
    public static PhysicalProjectFileSystem Instance { get; } = new();

    public bool FileExists(string path) => File.Exists(path);

    public bool DirectoryExists(string path) => Directory.Exists(path);

    public long FileLength(string path) => new FileInfo(path).Length;

    public byte[] ReadAllBytes(string path) => File.ReadAllBytes(path);

    public void WriteAllBytes(string path, byte[] content) => File.WriteAllBytes(path, content);

    public void Move(string source, string target, bool overwrite) => File.Move(source, target, overwrite);

    public void Copy(string source, string target, bool overwrite) => File.Copy(source, target, overwrite);

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public void DeleteFile(string path) => File.Delete(path);

    public void DeleteEmptyDirectory(string path) => Directory.Delete(path, recursive: false);

    public bool IsDirectoryEmpty(string path) => !Directory.EnumerateFileSystemEntries(path).Any();

    public IReadOnlyList<string> ChildDirectories(string path) =>
        [.. Directory.EnumerateDirectories(path, "*", new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = 0, IgnoreInaccessible = false })];

    public bool IsReparsePoint(string path) => new DirectoryInfo(path).Attributes.HasFlag(FileAttributes.ReparsePoint);

    public byte[] ReadPrefix(string path, int count)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var buffer = new byte[Math.Min(count, (int)Math.Min(int.MaxValue, stream.Length))];
        var read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        return buffer[..read];
    }
}
