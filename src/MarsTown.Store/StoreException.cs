namespace MarsTown.Store;

/// <summary>A tool error (exit code 2): no repository, a locked or unreadable database, bad arguments.</summary>
public class StoreException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The current directory is not inside a git repository (FR-017).</summary>
public sealed class RepositoryNotFoundException() : StoreException("no git repository found");
