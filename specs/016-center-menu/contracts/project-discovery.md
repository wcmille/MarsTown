# Contract: project discovery

An in-process contract of `MarsTown.Projects`. Rules and reasons: [research.md](../research.md) R2.

```csharp
public sealed record ProjectCandidate(string Name, string Path, bool IsWorktree, ProjectSetup Setup);
public enum ProjectSetup { Ready, NeedsSetup, NoSpecs }

public sealed record DiscoveryResult(IReadOnlyList<ProjectCandidate> Projects, DiscoveryProblem? Problem);
// DiscoveryProblem: RootMissing, RootUnreadable

public static class ProjectDiscovery
{
    public static DiscoveryResult Discover(string root, IProjectFileSystem fs);
    public static ProjectCandidate? Check(string root, string path, IProjectFileSystem fs); // the same rules for one path
}
```

## Rules

1. `Discover` enumerates only the direct child directories of `root`. It never recurses and never follows a link.
2. A child is a candidate when: its name is one path segment (no `\`, `/`, `:`, no `..`, no trailing space or dot) and does not start with `.`; it is not a reparse point (D7); `<child>\.git` exists as a directory, or as a file whose first line starts with `gitdir:` (`IsWorktree` = true, D6). The `specs` folder is no longer a condition (amended 2026-12-16): `Setup` is `NoSpecs` when `<child>\specs` is not a directory, `Ready` when `<child>\.marstown\manifest.json` and the store database both exist, otherwise `NeedsSetup`. Existence checks only; nothing is read.
3. Sorted by name, ordinal ignoring case, ties by ordinal.
4. A root that does not exist returns `RootMissing`; one that cannot be enumerated returns `RootUnreadable`; both return no projects and never throw. A child that cannot be inspected is skipped.
5. It starts no process, reads no file but the first line of a `.git` file (at most 512 bytes), and runs no project code.
6. `Check` applies the same rules to one path (used for the remembered project and again at OK); it returns null for a path that is not a direct child of `root` after full-path normalization (ignoring case), so `C:\GitProjects\..\Windows`, `C:\GitProjects\a\b`, `\\server\share\x` and a path with an alternate stream all return null.
7. The root is read at each dialog open and at OK; nothing is cached.

## Test names

`ProjectDiscoveryTests` (listing, sorting, worktree, dot folders, links, nested, missing root), `ProjectPathSafetyTests` (traversal, UNC, streams, case, trailing dot), `ProjectDiscoveryPerformanceTests` (200 children, `Category=Slow` not needed: in memory).
