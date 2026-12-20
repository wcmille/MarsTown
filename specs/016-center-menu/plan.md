# Implementation Plan: Center Menu

**Branch**: not applicable (spec directory `specs/016-center-menu`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/016-center-menu/spec.md`

## Summary

Add a menu button to the left end of the text log strip and a modal project dialog. The dialog lists MarsTown-enabled projects (git repositories with `specs/`) that are direct subfolders of `C:\GitProjects`. OK makes the project MarsTown-ready (a Picard agent, the tools, the colony database; items created only if missing), then switches the game to it live, and remembers it in `%LOCALAPPDATA%\MarsTown\settings.json` so it opens at the next launch. New headless code goes in a new library `MarsTown.Projects`; the two drawings go in `MarsTown.Scene`; the controller and the live switch go in `MarsTown.Game`; the store gets one method, `EnsureDatabase`. Built Red-Green throughout.

**Two slices (amended 2026-12-16, developer decisions in spec.md).** Slice 1, built first and alone: automated, idempotent provisioning of any git repository with `specs/` by NEW FILES ONLY (D3), as the command `marstown project provision <folder> [--check]` and `uninstall`, with the results created, skipped, needs-manual and failed, the manifest, the agent report channel for existing agents by hooks in a new settings file (D18, research R15) and the `cli` field of the settings file. Slice 2: settings and startup, discovery, the button, the dialog and the live switch, which calls the slice-1 library. The first real target is Starcross (a repository with no store and no report tool, and the status word `Implemented`, fixed by spec 003 T058 and T059).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`, as `Directory.Build.props`).

**Primary Dependencies**: none new. `System.Text.Json` and `System.IO` only. `MarsTown.Projects` references `MarsTown.Store` (for `EnsureDatabase` and `RepositoryLocator`) and `MarsTown.Colony` (for `GameStatusSync`); `MarsTown.Scene` has no new reference and keeps no MonoGame reference; MonoGame 3.8.6.1 stays in `MarsTown.Game`.

**Storage**: `%LOCALAPPDATA%\MarsTown\settings.json` (per machine). The colony store is unchanged and stays per repository (`<git-common-dir>/marstown/colony.db`).

**Testing**: xUnit. New `tests/MarsTown.Projects.Tests` (in-memory `IProjectFileSystem`, fake `ISettingsStore`, fake `IStoreProvisioner`); scene tests in `tests/MarsTown.Scene.Tests/Scenarios/`; controller and switch tests in `tests/MarsTown.Game.Tests`; `EnsureDatabase` tests in `tests/MarsTown.Store.Tests`; golden candidates in `tests/MarsTown.Game.Tests/Golden/candidates/`.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: one new library, one new test project, extensions of `MarsTown.Scene`, `MarsTown.Game` and `MarsTown.Store`.

**Performance Goals**: discovery of 200 folders under 200 ms (SC-007); the dialog opens within one frame after discovery; the switch is bounded by the store open and the first derive (as a launch today).

**Constraints**: shapes drawn by code, no asset files (004 FR-013); not by color alone (004 FR-016); the scene is a pure function; the game never commits, merges or pushes; no download; American spelling.

**Scale/Scope**: up to a few hundred project folders, ten rows visible.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | A menu in the game window that lets the developer choose which project the colony shows; the model stays headless (`MarsTown.Projects`), the UI is a second front end | Pass |
| II. Windows desktop app in C# | C#/.NET 10, `%LOCALAPPDATA%`, Windows paths | Pass |
| III. Red-Green TDD (non-negotiable) | Every code task is preceded by its failing test task and a "run, see red for the right reason" task (tasks.md) | Pass |
| IV. Markdown is definitive | The embedded templates link to the repository's own Markdown files; the style guide page `docs/style-guide/menu.md` is written first in Phase 1 | Pass |

Post-design re-check: pass. Complexity Tracking: one new library (justified in research R5), one new public store method.

## Project Structure

```text
src/MarsTown.Projects/                 NEW headless library
  IProjectFileSystem.cs, PhysicalProjectFileSystem.cs
  Settings/ ProjectSettings.cs, SettingsStore.cs, StartupResolver.cs
  Discovery/ ProjectCandidate.cs, ProjectDiscovery.cs
  Provisioning/ ProjectProvisioner.cs, ProvisioningPlan.cs, ProvisioningReport.cs, IStoreProvisioner.cs
  Provisioning/ ... also Manifest.cs, Uninstall.cs, ProvisioningResult.cs (created, skipped, needs-manual, failed)
  Templates/ Characters.md, Agent_Project.md, marstown.ps1, marstown-hook.ps1, settings.local.json, picard-orchestration.md, GEMINI.md   (created items; installed under .marstown/ except Characters.md, settings.local.json, .agents/skills/picard-orchestration/SKILL.md and GEMINI.md)
  (embedded by link: picard.md, colony-report-template.md, log-quota.ps1)
src/MarsTown.Store/ColonyStore.cs      + EnsureDatabase()
src/MarsTown.Scene/Menu/ MenuLayout.cs, MenuState.cs, MenuButtonDrawing.cs, MenuDialogDrawing.cs
src/MarsTown.Scene/SceneBuilder.cs     + SceneOptions (ProjectMenu, off by default)
src/MarsTown.Game/Menu/ ProjectMenuController.cs, ProjectSwitcher.cs
src/MarsTown.Game/Program.cs, MapWindow.cs   folder argument optional; startup decision; menu input
src/MarsTown.Cli/                      + `project provision [--check]` (slice 1, FR-030) and `project uninstall` (D17)
MarsTown.bat                           stops passing its own folder (D1)
tests/MarsTown.Projects.Tests/         NEW
docs/style-guide/menu.md               the look (Markdown first)
```

`MarsTown.sln` gains the two projects.

## Design decisions

1. **Headless first.** Everything that can be tested without a window is in `MarsTown.Projects` behind `IProjectFileSystem`, which has an in-memory fake. `PhysicalProjectFileSystem` is the only class touching `System.IO` in the library and is tested on a temporary folder.
2. **The scene option, not a new scene.** `SceneOptions.ProjectMenu` is null by default and then every existing scene, golden and test is byte-identical (FR-025, D12). With a model it adds the button, shifts the log and, if open, adds the dialog as the last (topmost) primitives with `menu:*` ObjectIds.
3. **Switch off to the side, swap in one step** (research R8): all failing steps happen before the swap, so a failure leaves the running project untouched. The old `MapSession` and `DeskController` are disposed after the swap.
4. **Provisioning ends at the first sync.** `EnsureDatabase` is new because `GameStatusSync` deliberately never creates a store; the sync runs after the database exists so the first draw of a new project is not stale.
5. **Settings are read once at launch** (by `StartupResolver`) and written only by a successful switch (and the `cli` refresh, D5). The game never rereads them while running.
6. **One launch function.** `Program.Open` takes an optional folder; `StartupResolver` decides; `Program.Launch(folder, clock)` stays as it is (tests call it) and the resolver's note is added to the new session's ticker.
7. **Hit testing** by the controller from `MenuLayout` rectangles while the dialog is open (research R3 open point), so no change to the map's hit test.
8. **Embedded sources by link** (research R6): the repository's Markdown remains the definitive source.

## Red-Green order (binding on tasks.md)

Every code task is preceded by its test task and a "run, see red for the right reason" step (an assertion failing, not a missing member; the stub with `NotImplementedException` is allowed only to make the test compile and the failure must be the assertion). A test that already passes because existing code does it is a characterization test: break the code on purpose once, see it fail, revert. Order:

SLICE 1 (first, alone): baseline and scaffolding (T001, T003); settings store (T004 to T009); `EnsureDatabase` (T018, T019); the spike on Claude Code's hooks (T046); provisioning plan, apply, rollback, manifest, uninstall (T020 to T026c); the Starcross-shaped new-files-only tests (T049); the hook script (T047, T048); the CLI command (T050, T051, T026d); the end-to-end and the checks (T052, T053).

SLICE 2:

1. The style guide page (T002).
2. Startup decision (US3, T010 to T012).
3. Discovery and path safety (US1, US6).
4. (provisioning is slice 1.)
5. Scene: button, log shift, dialog, option (US1, US4).
6. Controller and switch (US2, US4).
7. Game wiring: `Program`, `MapWindow`, `MarsTown.bat` (US3).
8. Golden candidates.
9. Polish: checks, links, history, status.

## Images that change

None of the approved goldens (D12). New candidates only: `menu-button`, `menu-dialog`, `menu-dialog-empty`, `menu-dialog-confirm`, `menu-dialog-640`.

## Complexity Tracking

| Item | Why |
|---|---|
| New library `MarsTown.Projects` | file-system logic that must be tested without a window and does not belong to the colony model or the store (research R5) |
| `ColonyStore.EnsureDatabase` | the store has no way to create a database without writing a report; adding a report just to create it would put a fake event in the log |
| `SceneBuilder` option | keeps 004 to 015 goldens unchanged |

## Amendment 2026-12-18: a fast click on the menu button (FR-034)

`MapWindow.UpdateClicks` reads the left button once per update, so a press and release between two reads is lost. 004's amendment of the same date (FR-033, FR-034) replaces the polling with a queue of input events for its rotate buttons and its middle drag; the menu button uses that queue. The lost fast click has this cause; whether 004's drag that needs a pause shares it is not established (004 T091 diagnoses it). Build after 004 T093; no separate input code here.
