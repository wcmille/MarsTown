namespace MarsTown.Colony.Sources;

/// <summary>
/// Runs one read-only git command in <paramref name="folder"/>: its exit code and trimmed standard output. The real one
/// is <see cref="GitReader"/>'s; tests pass a fake to count the processes a read would start.
/// </summary>
public delegate (int ExitCode, string Output) GitRun(string folder, params string[] args);
