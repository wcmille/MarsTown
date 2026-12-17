# Contract: the settings file and the startup decision

An in-process library contract of `MarsTown.Projects` (no CLI, no network). Schema: [data-model.md](../data-model.md).

## Types

```csharp
public sealed record ProjectSettings(int Version, string Root, string? Project, string? Cli);

public interface ISettingsStore
{
    SettingsReadResult Read();                       // never throws
    SettingsWriteResult Write(ProjectSettings next); // atomic; never throws
}

public sealed record SettingsReadResult(SettingsState State, ProjectSettings Settings);
// State: Missing, Valid, Unreadable, Newer

public sealed record SettingsWriteResult(bool Ok, string? Reason);

public sealed record StartupDecision(string Folder, StartupSource Source, string? Note);
// StartupSource: Argument, Remembered, StartingFolder

public static class StartupResolver
{
    public static StartupDecision Resolve(string? folderArgument, ISettingsStore settings, IProjectFileSystem fs, string currentDirectory);
}
```

`IProjectFileSystem` is the narrow file-system port shared with discovery and provisioning (exists, is directory, is reparse point, read first line, enumerate direct child directories, create, write, delete); tests use an in-memory one.

## Rules

1. `Read` returns defaults (`root` = `C:\GitProjects`, no project, no cli) for `Missing`, `Unreadable` and `Newer`. It reads at most 64 KiB, never throws, never writes, never creates the folder.
2. `Write` creates `%LOCALAPPDATA%\MarsTown` when missing, keeps unknown fields of the file it read, writes `settings.json.tmp` then replaces `settings.json`. When the previous state was `Unreadable` or `Newer` it first copies the old file to `settings.json.bad` (D10). A failure returns `Ok = false` with a one-line reason and leaves the old file.
3. `StartupResolver.Resolve`:
   - a non-empty `folderArgument` returns `(argument, Argument, null)` and calls neither `Read` nor `Write`;
   - otherwise `Read`; for `Valid` with a `project`, the project is checked by the discovery rules (a direct child of `root`, enabled, not a reparse point, name a single segment) and, when it passes, returns `(project, Remembered, null)`;
   - otherwise returns `(currentDirectory, StartingFolder, note)` where the note is `unavailable` (a project was remembered but fails), `settings-unreadable` (state `Unreadable` or `Newer`), or none (no file, or a file without a project).
4. The resolver never writes. Only the switch writes (FR-014), and the `cli` field is refreshed by the game start (D5) through the same `Write`, only when it differs and the state is `Missing` or `Valid`.
5. `--render` and `--render-sheet` never construct an `ISettingsStore`.

## Test names (for tasks.md)

`SettingsStoreTests`, `SettingsFileFaultTests`, `StartupResolverTests` in `tests/MarsTown.Projects.Tests`.
