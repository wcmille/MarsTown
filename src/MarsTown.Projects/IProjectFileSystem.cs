namespace MarsTown.Projects;

/// <summary>
/// The file operations of <c>MarsTown.Projects</c> (plan design decision 1): the provisioner and the settings store
/// touch the disk only through this, so tests run on an in-memory fake. Paths are absolute.
/// </summary>
public interface IProjectFileSystem
{
    bool FileExists(string path);

    bool DirectoryExists(string path);

    /// <summary>The size of a file in bytes.</summary>
    long FileLength(string path);

    byte[] ReadAllBytes(string path);

    /// <summary>Writes a whole file, creating it or replacing its content.</summary>
    void WriteAllBytes(string path, byte[] content);

    /// <summary>Moves a file; with <paramref name="overwrite"/> false it fails when the target exists.</summary>
    void Move(string source, string target, bool overwrite);

    /// <summary>Copies a file; with <paramref name="overwrite"/> false it fails when the target exists.</summary>
    void Copy(string source, string target, bool overwrite);

    void CreateDirectory(string path);

    void DeleteFile(string path);

    /// <summary>Deletes a folder that is empty; fails when it is not.</summary>
    void DeleteEmptyDirectory(string path);

    bool IsDirectoryEmpty(string path);

    /// <summary>The full paths of the folders directly inside <paramref name="path"/>; never recurses (016 project discovery).</summary>
    IReadOnlyList<string> ChildDirectories(string path);

    /// <summary>True for a junction or a symbolic link (016 D7).</summary>
    bool IsReparsePoint(string path);

    /// <summary>At most the first <paramref name="count"/> bytes of a file.</summary>
    byte[] ReadPrefix(string path, int count);
}
