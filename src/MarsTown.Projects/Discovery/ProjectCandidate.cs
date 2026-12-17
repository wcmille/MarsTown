namespace MarsTown.Projects.Discovery;

/// <summary>Whether a listed repository can be opened as it is (016 FR-005, amended 2026-12-16).</summary>
public enum ProjectSetup
{
    /// <summary>It has <c>specs/</c>, the install manifest and the colony database.</summary>
    Ready,

    /// <summary>It has <c>specs/</c> but no manifest or no database: choosing it sets it up first, after a confirmation.</summary>
    NeedsSetup,

    /// <summary>It has no <c>specs/</c> folder: listed grayed, it cannot be chosen.</summary>
    NoSpecs,
}

/// <summary>A git repository that is a direct subfolder of the projects root (contracts/project-discovery.md).</summary>
public sealed record ProjectCandidate(string Name, string Path, bool IsWorktree, ProjectSetup Setup);

/// <summary>Why nothing could be listed.</summary>
public enum DiscoveryProblem
{
    RootMissing,
    RootUnreadable,
}

/// <summary>The repositories under the root, sorted by name, or the problem with the root.</summary>
public sealed record DiscoveryResult(IReadOnlyList<ProjectCandidate> Projects, DiscoveryProblem? Problem);
