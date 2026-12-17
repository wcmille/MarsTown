# Contract: provisioning a selected project

An in-process contract of `MarsTown.Projects`. The developer approves this list (Draft decisions D2, D3, D4, D5, D13 in [spec.md](../spec.md)). The game is read-only today except the launch status sync (003 FR-014, 004 FR-015); provisioning is a new write.

```csharp
public sealed record ProvisioningItem(string Id, string Target, ItemMode Mode, ItemState State, string? Detail);
public sealed record ProvisioningPlan(string Project, IReadOnlyList<ProvisioningItem> Items) { bool NothingToDo; }
public sealed record ProvisioningReport(bool Ok, IReadOnlyList<ProvisioningItem> Items, IReadOnlyList<string> LeftBehind);

public sealed class ProjectProvisioner
{
    public ProvisioningPlan Plan(string project, IProjectFileSystem fs, IRepositoryProbe repository); // no writes
    public ProvisioningReport Apply(ProvisioningPlan plan, IProjectFileSystem fs, IStoreProvisioner store); // writes
}
```

## Inventory

"Created only if missing" is the rule for every row: an existing target is never overwritten, never changed, never deleted. Targets are relative to the selected project folder unless marked store. Sources are paths in this (MarsTown) repository.

| Id | Item | Target | Source in this repository | Mode |
|---|---|---|---|---|
| P1 | Picard agent definition | `.claude/agents/picard.md` | `.claude/agents/picard.md` | Copy if missing |
| P2 | Characters table (Picard's row and rules only) | `docs/Characters.md` | trimmed from `docs/Characters.md` (new template, the Picard row, "Picard" bullet, "Starting an agent", "While it works", "Saving quota", "Merging", "Stopping"; the other six rows and their rules left out) | Create if missing |
| P3 | Project facts for the agents (minimal) | `.marstown/docs/Agent_Project.md` | new template adapted from `docs/Agent_Project.md`: the "Every run" bullets that are not C#-specific and the whole "Report to the colony" section, with the `marstown` command written as `.marstown/tools/marstown.ps1` | Create if missing |
| P4 | Colony report template | `.marstown/docs/colony-report-template.md` | `docs/colony-report-template.md` | Copy if missing |
| P5 | `marstown` command shim | `.marstown/tools/marstown.ps1` | NEW, no source file here: reads `cli` from `%LOCALAPPDATA%\MarsTown\settings.json` (D5) and runs it with the arguments and standard input given | Create if missing |
| P6 | Quota log tool | `.marstown/tools/log-quota.ps1` | `tools/log-quota.ps1` | Copy if missing |
| P7 | Ignore rule | `.gitignore`, line `dev_tools/` | `.gitignore` line `dev_tools/` (D4) | Append the line if missing; create the file if absent |
| P8 | Folders | `.marstown/` (and its `docs/` and `tools/`), `docs/`, `.claude/agents/` | n/a | Create if missing, as parents of the items above |
| P9 | Colony database | store: `<git-common-dir>/marstown/colony.db` | schema in `src/MarsTown.Store/Schema/schema.sql`, created by `ColonyDatabase.OpenForWrite` through the new `ColonyStore.EnsureDatabase` | Create if missing; migrate if older (the store's own code, not an overwrite) |
| P10 | First status copy | store rows for `specs/` | `GameStatusSync.Run` (003 FR-014) | Runs after P9 on every switch (an existing, bounded write; it is not provisioning of a file) |
| P11 | Install manifest | `.marstown/manifest.json` | NEW, written by the provisioner (schema in [data-model.md](../data-model.md)) | Created with P1 to P7, updated at the end of a successful run; never overwritten by a run that did nothing |

Not provisioned (decided in R4, D3): the other six agents (Floyd, Carol, Scrooge, Hodor, Xavier, Wright); `docs/Orchestration_Notes_Picard.md`, `docs/Orchestration_Open_Items_Picard.md` (Picard creates them); `tools/check.ps1`, `tdd_check.ps1`, `new-worktree.ps1`, `clean-merged.ps1`, `complexity.py`, `spec-status.mjs`, `check-md-links.mjs`; `.specify/` and the speckit skills; `docs/style-guide`, `docs/wiki`; `CLAUDE.md`; `MarsTown.bat`; any commit.

## Order

P8 folders, then P1, P2, P3, P4, P5, P6, P7, then the manifest P11 (written last of the files, so it lists only what exists), then P9, then (outside provisioning proper) P10. The store is last so a file failure never leaves a database behind that this run created.

## Rules

1. `Plan` writes nothing. It marks each item `Present` or `Missing`. P9 is `Present` when the database file exists (its schema version is checked by `EnsureDatabase` at Apply, which is a no-op when current). The plan's `NothingToDo` is true when every item is `Present` and P9 is current.
2. `Apply` does only `Missing` items, in order, and records each outcome. It never opens an existing target for writing, except to append P7's one line (read the whole file; if a line equals `dev_tools/` or `/dev_tools/` or `dev_tools`, nothing; else append `dev_tools/` with the file's own line ending, adding one before it when the file does not end with a newline).
3. New files are written to `<name>.marstown-tmp` then moved into place (no half file), and a created item is recorded for rollback.
4. A failure stops the run. Rollback deletes, in reverse order, the files and the folders (only when empty) this run created, and for P9 deletes `colony.db`, `colony.db-wal` and `colony.db-shm` only if this run created the database and it holds no events; P7's appended line is removed again (the file is deleted when this run created it). `LeftBehind` lists what could not be removed. Existing files are never in the rollback list.
5. The text of every created file is an embedded template or a link to a repository file (research R6); nothing is downloaded, and the content never contains the machine's paths, the user's name or a secret.
6. No process is started except through `IRepositoryProbe` (the store's `RepositoryLocator`, `git rev-parse`). No project file is read except `.git` (first line), the existence of items and `.gitignore` (read for P7).
7. Nothing is staged or committed.
8. The report's counts feed the log line `added` (the number of files created, not the database).

## Switch order (used by the controller, plan.md)

1. `ProjectDiscovery.Check` (still enabled, still a direct child).
2. `Plan`; when not `NothingToDo`, show the confirm list (D2); Cancel returns to the list.
3. `Apply`; on failure, log `setup-failed`, stay.
4. `GameStatusSync.Run` for the project (P10).
5. Build the new `MapSession` and `DeskController`; on failure, log `switch-failed`, stay (files provisioned in step 3 stay: they are valid, and a second try finds them `Present`).
6. Swap on the game thread; reset camera and ticker; dispose the old session.
7. Save the settings (FR-014); on failure log `not-remembered`.
8. Log `opened` and, when files were created, `added`.

A failure at step 5 does not roll back step 3: the items are correct for a project that can be opened later, and the log names the real cause. Rollback is for a run that did not finish provisioning (FR-018).

## Test names

`ProvisioningPlanTests`, `ProvisioningApplyTests` (empty repo, partial, complete, never overwrites, byte-for-byte), `ProvisioningRollbackTests` (failure injected at each step, rollback failure gives a partial report), `ProvisioningSafetyTests` (no process but the probe, no project file read, no staging), `EmbeddedTemplateTests` (the linked sources exist and are the repository's bytes; the trimmed `Characters.md` rows are found in `docs/Characters.md`), `EnsureDatabaseTests` (in `tests/MarsTown.Store.Tests`: creates, idempotent, migrates, locked).

## Agent channel (FR-027, D15, research R14)

`.marstown/tools/marstown.ps1` (P5) is the one way an agent in a provisioned project reaches MarsTown data.

1. It reads `cli` from `%LOCALAPPDATA%\MarsTown\settings.json` (the file must be valid JSON, at most 64 KiB; any other field is ignored, in particular `project` and `root`).
2. With no readable `cli`, or a `cli` that does not exist, it writes "MarsTown is not installed on this machine: start MarsTown once" to standard error and exits 2.
3. Otherwise it runs `dotnet <cli> <arguments>` with the caller's arguments passed through as an array (no string building), the caller's standard input and the caller's current directory unchanged, and returns the CLI's exit code.
4. The CLI finds the store from that current directory (`RepositoryLocator`, `git rev-parse`); nothing in the shim names a store, a project or an id.
5. It never reads a project file, never writes anywhere, and is never run by the game.

Test names: `MarsTownShimTests` in `tests/MarsTown.Projects.Tests` (run the template under Windows PowerShell with a fake `cli`: no settings gives exit 2 and the message; a `cli` gives pass-through of arguments, stdin, current directory and exit code; `project` in the settings is ignored; a report sent from a worktree of B with `project` A lands in B's store, `Category=Slow` only if it starts the real CLI).

## Convention: one folder, one manifest (developer note 2026-12-16; Draft decision D16)

Everything MarsTown provisions into a project is recognizable and removable.

1. **One dedicated folder, `.marstown/`**, holds everything MarsTown owns that can live anywhere: `.marstown/manifest.json`, `.marstown/tools/` (P5, P6), `.marstown/docs/` (P3, P4). The name and the folder are fixed; nothing else in the project uses it.
2. **Items that must sit where another program looks stay there**, and are listed in the manifest: `.claude/agents/picard.md` (P1; Claude Code loads project agents only from `.claude/agents`), `docs/Characters.md` (P2; `picard.md` is copied verbatim and tells Picard to read exactly that path) and the `.gitignore` line (P7). They are the only things outside `.marstown/`. Their file names carry no prefix (a renamed `picard.md` would stop being Picard's definition); the manifest is what recognizes them.
3. **The manifest** is the install record. Only items this run created are listed (an item that already existed is never listed, so uninstall can never touch it). Uninstall removes an item only when the file's current SHA-256 equals the hash in the manifest (an edited file is kept and reported), then removes the empty folders it created, then `manifest.json`, then `.marstown/` when empty. The colony database is not an item of the manifest: it is data, held outside the working tree, and is removed only by an explicit second choice (D17).
4. `.gitignore`: the manifest records the appended line; uninstall removes that line only when it is still there; a `.gitignore` this run created is removed only when it still holds exactly that line.
5. A `.marstown/` folder that exists without a manifest is treated as damaged: provisioning adds missing items, writes a manifest listing only what this run creates, and never lists the files it did not create.
6. Because `.marstown/tools/` is not `tools/`, a project's own `tools/` folder is never touched. Paths inside the copied files that mention `tools/` or `docs/` are rewritten by the templates to the `.marstown/` locations (check in `EmbeddedTemplateTests`); `log-quota.ps1` is checked to work from `.marstown/tools/` (it must write to the project's `dev_tools/`, not next to itself).

## Uninstall (in scope, library and command; D17)

```csharp
public sealed record UninstallPlan(string Project, IReadOnlyList<UninstallItem> Items);   // Remove, KeepEdited, KeepMissing
public sealed record UninstallReport(bool Ok, IReadOnlyList<UninstallItem> Items, IReadOnlyList<string> LeftBehind);
ProjectProvisioner.PlanUninstall(project, fs); ProjectProvisioner.Uninstall(plan, fs, bool removeStore, IStoreProvisioner store);
```

Rules: the plan reads only `.marstown/manifest.json` and the listed files (hash check); `Uninstall` deletes only items marked `Remove`; an edited item (hash differs) is `KeepEdited` and named in the report; a missing item is `KeepMissing`; nothing outside the manifest is ever deleted; no process but the probe; no git state changes. With `removeStore` true (explicit, default false) it also deletes `colony.db`, `-wal` and `-shm` in `<git-common-dir>/marstown/` after the developer's confirmation that the events will be lost. A project that is open in the game is not uninstalled by the game (the command refuses when the project is the one the game's settings remember, unless `--force`; D17). The entry point is the CLI command `marstown project uninstall [--remove-store]` run in the project (its own contract, a task below); a dialog button for it is out of scope (a later spec).
