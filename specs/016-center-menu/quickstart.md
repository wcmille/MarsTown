# Quickstart: Center Menu

**Slice 1 first (steps A to D): provision a repository, then open it. The menu steps (1 to 7 below) are slice 2.**

## Slice 1: make Starcross MarsTown-ready, then open it

A. Preview (writes nothing): `dotnet run --project src/MarsTown.Cli -- project provision C:\GitProjects\Starcross --check`. Expect one line per item, each with a `would-` result: `would-skip P1 .claude/agents/picard.md exists`, `would-skip P2 docs/Characters.md exists`, `would-create` for the `.marstown/` files, `.claude/settings.local.json` and the colony database, and no `would-need-manual` line unless `.marstown/` is not git-ignored in Starcross (then the line to add to `.gitignore` is printed; nothing is changed). Exit code 0.
B. Provision (adds new files only, no manual step): `dotnet run --project src/MarsTown.Cli -- project provision C:\GitProjects\Starcross`. Expect the same lines with `created` and `skipped`; exit 0. In Starcross `git status` shows only new untracked files (`.marstown/`, perhaps `.claude/settings.local.json`) and no modified file; the colony database is under Starcross's git common directory, outside the working tree.
C. Run it again: every item is `skipped`, nothing is written, exit 0 (idempotent). If Starcross already had `.claude/settings.local.json`, that line is `needs-manual` with the hooks JSON to add by hand, and the file is untouched.
D. Open it: `MarsTown.bat C:\GitProjects\Starcross`. Expect the map to show a building for each of Starcross's 56 specs, the 47 `Implemented` specs as Planned (the status text shown verbatim, no `status-unrecognized` warning; needs spec 003 T058 and T059), its eleven agents as houses, and the text log without errors. When a Starcross agent next starts or stops under Claude Code, its house shows the report (needs the spike T046 facts to hold). To undo: `dotnet run --project src/MarsTown.Cli -- project uninstall C:\GitProjects\Starcross` (removes only unedited files MarsTown created; the database is kept unless `--remove-store`).

## Slice 2: the menu

Prerequisites: the .NET 10 SDK and the local NuGet cache only (no downloads). Features 002 to 006 are built.

1. Headless logic: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Projects.Tests`. Expect all green: `SettingsStoreTests`, `StartupResolverTests`, `ProjectDiscoveryTests`, `ProjectPathSafetyTests`, `ProvisioningPlanTests`, `ProvisioningApplyTests`, `ProvisioningRollbackTests`, `ProvisioningSafetyTests`, `EmbeddedTemplateTests`.
2. Store method: `tools/check.ps1 -Only MarsTown.Store.Tests` (`EnsureDatabaseTests`).
3. Drawing: `tools/check.ps1 -Only MarsTown.Scene.Tests` (`MenuButtonTests`, `MenuDialogTests`, `MenuNotByColorAloneTests`, `MenuOffByDefaultTests`).
4. Controller and switch: `tools/check.ps1 -Only MarsTown.Game.Tests` (`ProjectMenuControllerTests`, `ProjectSwitcherTests`, `ProgramLaunchTests`, `RenderNeverTouchesSettingsTests`). The candidate images in `tests/MarsTown.Game.Tests/Golden/candidates/` (`menu-*.png`) are skipped until promoted; no approved image in `Golden/` changes.
5. To see it: `MarsTown.bat` (no argument). With no settings file it opens the MarsTown folder. Click the square button at the bottom left (or press F2), pick a project that has `specs/` and a `.git` under `C:\GitProjects`, press OK. If the project lacks the Picard agent, tools or database, the dialog lists what will be added; press OK to add them. The map reloads and the log says "Opened project <name>." Close and start `MarsTown.bat` again: the same project opens. Delete or rename that folder and start again: the MarsTown folder opens with a note in the log.
6. The settings file: `%LOCALAPPDATA%\MarsTown\settings.json` (schema in [data-model.md](data-model.md)). Delete it to forget the project. `marstown-game --render ...` never touches it.
7. The added files are uncommitted in the project; review them with `git status` there and commit them if you want them.
