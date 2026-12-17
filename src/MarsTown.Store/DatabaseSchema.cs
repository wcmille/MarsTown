namespace MarsTown.Store;

/// <summary>The colony database on disk compared with this tool's schema (016 P9).</summary>
public enum DatabaseSchema
{
    /// <summary>No database file.</summary>
    Missing,

    /// <summary>A database at an older schema: the next write migrates it.</summary>
    Older,

    /// <summary>A database at this tool's schema.</summary>
    Current,

    /// <summary>A database written by a newer tool, or a file that is not a colony database.</summary>
    Unknown,
}
