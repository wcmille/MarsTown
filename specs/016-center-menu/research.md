# Research: Center Menu

Open choices are the Draft decisions D1 to D14 in [spec.md](spec.md). Everything else is decided here.

## R1 The developer's answers (2026-12-16, binding)

| # | Answer |
|---|---|
| 1 | "MarsTown enabled" is a git repository with specs. When a project is selected MarsTown makes sure it has a Picard agent, any tools needed for MarsTown, a database, etc. |
| 2 | Only direct subfolders of the root; worktrees and nested folders are not listed. |
| 3 | The root `C:\GitProjects` is a setting stored with the remembered project, default `C:\GitProjects`; to be enhanced later. |
| 4 | Switch live: map, camera, colony store, desk and log reload without a restart. |
| 5 | A remembered project that is gone or no longer enabled: fall back to the folder the game starts in today and show a one-line note in the text log. |
| 6 | Dialog centered; project names with the current one marked; OK and Cancel; Esc cancels; double-click selects and confirms; arrows and Enter work. No mockup. The button: a large square sized to the height of the text log strip, flush left of the log, the log shrinks by its width, stays on resize and full screen, the desk keeps 1280 by 720. |
| 7 | Yes to the button placement. |
| 8 | A `.json` settings file in `%LOCALAPPDATA%\MarsTown`; not in a colony store; `--render` never reads or writes it. |
| 9 | A new spec; nothing amended in place; say how the launch folder from 004 changes. |

## R2 What "MarsTown enabled" tests (answer 1)

A direct subfolder `X` of the root is enabled when all hold, using only file-system checks (no process, no project code):

1. `X` is a directory, not a reparse point, name not starting with a dot (D7).
2. `X\.git` exists as a directory (a normal clone) or as a file (a linked worktree, D6; the file must start with `gitdir:`).
3. `X\specs` exists as a directory.

Why no `git` call: starting git in an untrusted repository can run its configured helpers; a plain existence check cannot, and it is fast (SC-007). The store's `RepositoryLocator` does call `git rev-parse` once a project is selected, as it does today for the folder the game opens; that is existing behavior. A folder whose `.git` is damaged passes R2 and fails later at the switch, which is the "switch cannot be completed" path (US2 sc.3).

## R3 Audit: what exists today (read-only, 2026-12-16)

| Need | Today | Evidence |
|---|---|---|
| Launch folder | `marstown-game <folder>` is required; `[var folder] => Open(folder)`; no folder is a usage error (exit 2); `MarsTown.bat` passes `%~dp0.` (its own folder) | `src/MarsTown.Game/Program.cs` `Run`, `Open`; `MarsTown.bat` |
| Launch write | `Launch` runs `GameStatusSync.Run` then builds `MapSession.ForFolder` and `DeskController.ForFolder` | `Program.Launch` |
| Status sync never creates a store | "It never creates a store" | `src/MarsTown.Colony/GameStatusSync.cs` |
| Store creation | `ColonyDatabase.OpenForWrite` creates the folder, file, WAL mode and schema; only a report insert calls it today | `src/MarsTown.Store/Schema/ColonyDatabase.cs`, `ColonyStore.Insert` |
| Store location | `<git-common-dir>\marstown\colony.db` | `RepositoryInfo.DatabasePath` |
| Text log | the ticker strip, `TickerStripHeight` = 4 lines x 14 px + 12 = 68 px | `SceneBuilder.cs` |
| Session objects | `MapSession` and `DeskController`, one each per folder | `Program.Launch` |
| Settings in AppData | none | grep for `LocalApplicationData` finds nothing |
| Menu, dialog, buttons | none; the scene has no screen-anchored clickable parts except the desk panel (006) | `src/MarsTown.Scene`, `src/MarsTown.Game/Desk` |

Open point for the build (task T031): how `MapSession` takes mouse hits for screen-anchored parts. The plan assumes the scene's `ObjectId` and topmost-polygon hit test already serve a screen-anchored polygon (the ticker and banner are screen-anchored parts, 004 FR-026); if the hit test is world-based, the dialog hit test is done by the controller from the model's own rectangles, which are plain data.

## R4 What a project needs: the inventory (answer 1, "etc." resolved)

Method: read what the agents' own rules read, and what MarsTown reads from a project.

- Picard's definition ([.claude/agents/picard.md](../../.claude/agents/picard.md)) reads `docs/Orchestration_Notes_Picard.md` and `docs/Orchestration_Open_Items_Picard.md` (both "create if missing", so Picard makes them) and `docs/Characters.md` before running any agent.
- `docs/Agent_Project.md` is what every agent reads for project facts ("rewrite this file" for another project, its own first lines); its "Report to the colony" section is the part MarsTown needs.
- Reports reach the store through the `marstown` command; in this repository it is `dotnet run --project src/MarsTown.Cli -- report`, which does not exist in another project (D5).
- `tools/log-quota.ps1` is used by Picard's rule (notes item 6) and writes `dev_tools/quota.csv`, which `.gitignore` here ignores.
- The store, and the first copy of the spec statuses (003 FR-014), are what the map reads.
- `docs/colony-report-template.md` is the report format agents are pointed to.
- C#-specific or MarsTown-specific items are not needed: `tools/check.ps1`, `tdd_check.ps1`, `new-worktree.ps1`, `clean-merged.ps1`, `complexity.py`, the other six agents (their houses come with Belle's feature, Vision), the speckit skills, the constitution, the style guide and wiki.

The result is the table in [contracts/provisioning.md](contracts/provisioning.md); D3 and D4 are the developer's approval of it.

## R5 Why a new library `MarsTown.Projects`

Discovery, settings, startup decision and provisioning are file-system logic with no drawing and no MonoGame. They sit beside `MarsTown.Store` and `MarsTown.Colony` (headless libraries, constitution I: the model is headless, the UI is a second front end) and are tested with a fake file system. `MarsTown.Scene` gets only the two drawings (model in, primitives out). `MarsTown.Game` gets the controller and the switch. Alternatives rejected: putting the logic in `MarsTown.Game` (untestable without a window and it would grow `Program` and `MapWindow`); putting it in `MarsTown.Colony` (the colony model is about specs and agents, not the machine's folders).

## R6 Embedding the template files

Verbatim items (Picard's definition, the report template, `log-quota.ps1`) are linked into `MarsTown.Projects` as embedded resources straight from their repository paths (`<EmbeddedResource Include="..\..\.claude\agents\picard.md" LogicalName="templates/picard.md" />`). The repository file stays the definitive source (constitution IV) and a template cannot drift; a changed `picard.md` reaches new projects at the next build. The three created items (trimmed `Characters.md`, minimal `Agent_Project.md`, `marstown.ps1`) are small text templates under `src/MarsTown.Projects/Templates/` and have a test that they parse as what they claim (a table with the Picard row; the report section; a script with the settings lookup). Drift of the trimmed `Characters.md` from the full one is checked by a test that every Picard row cell is found in `docs/Characters.md`.

## R7 Settings file shape and the round trip

JSON with a top-level object and a `version`. Read with `System.Text.Json.Nodes.JsonNode` so unknown fields survive a write (FR-013). Writes go to `settings.json.tmp` in the same folder and `File.Replace` (or `File.Move` with overwrite when the target is missing), which is atomic on NTFS. A file over 64 KiB is treated as unreadable (it is not ours). Details in [data-model.md](data-model.md) and [contracts/settings-file.md](contracts/settings-file.md).

## R8 Live switch: what must be rebuilt

Today a launch builds three things from a folder: the status sync, `MapSession.ForFolder` and `DeskController.ForFolder` (Program.Launch). `MapWindow` holds them. A switch builds a new set off to the side (steps that can fail first: validate, provision, open the store and the model), then swaps the window's references in one statement on the game thread and disposes the old set; the camera is reset (`Camera.Default`), the ticker is replaced (D9), hover and desk selection are dropped. A failure before the swap leaves the old set untouched. Full list and order in [contracts/provisioning.md](contracts/provisioning.md) ("Switch order") and [plan.md](plan.md).

## R9 Layout numbers

At 1280 by 720: the strip is y 652 to 720; the button is x 0 to 68, y 652 to 720; the log's left edge moves from today's x to today's x + 68 and its width shrinks by 68. The dialog is 480 by 376: title bar 40, ten rows of 28 (280), footer 56; centered, so at 1280 by 720 it is at x 400, y 172; at the 640 by 480 minimum at x 80, y 52. The backdrop dims the whole window by 50% black. All numbers are constants in one `MenuLayout` and are changeable.

## R10 Hit regions

Primitives carry an `ObjectId`: `menu:button`, `menu:row:<n>`, `menu:ok`, `menu:cancel`, `menu:scroll-up`, `menu:scroll-down` and `menu:backdrop`. The backdrop swallows clicks (D14).

## R11 Golden candidates and images (optimistic policy, Orchestration_Notes_Picard item 9)

Candidates, each with its test skipped until Picard promotes it when the developer says nothing: `menu-button` (the strip with the button, no dialog), `menu-dialog` (four projects, one current, one selected), `menu-dialog-empty` ("No MarsTown projects were found", OK disabled), `menu-dialog-confirm` (the setup list), and `menu-dialog-640` (the smallest window). No approved golden is edited because the option is off by default (D12). No mockup (answer 6).

## R12 Risks

- A project with thousands of specs makes the first draw slow: unchanged from 004.
- `git rev-parse` in a repository with an untrusted `safe.directory` setting exits non-zero: the store reports "not a git repository"; the switch fails with the log line (US2 sc.3).
- Two MarsTown windows over one settings file: last writer wins on the project; each window opens its own project in its own session and never reads the file again after launch.

## R13 Where provisioned things live: the options (developer note 2026-12-16; Draft decision D15)

Developer: "We could do something else for storing these things, but they will have to go somewhere, and the agents will need to have a way to communicate to the MarsTown specific data." The location is not fixed by this spec; the options and the recommendation:

| Option | What goes where | For | Against |
|---|---|---|---|
| A. In the project, store under git (today's pattern) | `.claude/agents/picard.md`, `docs/*`, `tools/*` in the working tree; `colony.db` in `<git-common-dir>/marstown/` | Claude Code loads project agents only from the project's `.claude/agents`; the project's agents and tools are then versionable and visible; the store is found from any worktree with `git rev-parse` and needs no id; existing store code and tests (002) unchanged; every report goes to the project the agent works in | writes untracked files into a repository (hence D2's confirmation); a copy of a template can age (never overwritten, so it stays as the project had it) |
| B. All under `%LOCALAPPDATA%\MarsTown\projects\<id>\` | agents, tools and the database per project id in the machine folder | nothing is written into the repository; one place to inspect or delete | Claude Code would not load an agent from there (a user-level `~/.claude/agents` file applies to every project, not one); agents have no tool on their path without a pointer file in the project anyway; needs a project id and a path-to-id map that breaks when a folder moves; worktrees need mapping; the database leaves the git common directory, so 002's location rule, `RepositoryInfo.DatabasePath` and its tests change; the data is lost with the profile |
| C. Mix (recommended) | A for what agents load or run (agent, docs, tools) and for the store; `%LOCALAPPDATA%\MarsTown` only for per-machine facts (`settings.json`: root, remembered project, `cli`) | each kind of data lives where its reader looks: Claude Code reads the project, git finds the store, the game finds the machine settings; no project id; nothing machine-specific is committed | still writes into the repository (D2, D4) |
| D. In the project, store too | `colony.db` inside the working tree (for example `.marstown/`) | simple to find | a database in the working tree is shared badly between worktrees (each would have its own) and must be ignored; breaks "one database for the whole repository" (Vision) |

Recommendation: C. It keeps the current store rule (Vision: one database per repository, shared by all worktrees), keeps the provisioned items where Claude Code and the agents look, and puts only machine facts in AppData. If the developer chooses B, the contract changes in one place: the targets column of [contracts/provisioning.md](contracts/provisioning.md), plus a pointer file in the project and a store-location change in 002; the tasks for B are not written.

## R14 How an agent reaches its project's MarsTown data (the agent channel; Draft decision D15)

Today an agent reports with the `marstown` command (CLI, `src/MarsTown.Cli`) or by calling the store port: `MarsTownCommand.Run(args, stdin, stdout, Environment.CurrentDirectory, clock)`. The store location is not an argument; it is found from the process's current directory: `RepositoryLocator` runs `git rev-parse --git-common-dir --show-toplevel` there and the database is `<git-common-dir>/marstown/colony.db` (`RepositoryInfo.DatabasePath`), each row keyed by worktree path and branch. In this repository agents start the CLI with `dotnet run --project src/MarsTown.Cli -- report`, which exists only in the MarsTown repository.

What an agent in any enabled project needs, and how each is provided:

| Need | Provided by | Notes |
|---|---|---|
| A command on its path | `.marstown/tools/marstown.ps1` in the project (P5): `$report | powershell -NoProfile -File .marstown/tools/marstown.ps1 report` (the same arguments as `marstown`) | The shim is a committed-safe file: it holds no machine path. It finds the CLI through the `cli` field of `%LOCALAPPDATA%\MarsTown\settings.json` (written by the game, D5) and runs it with the agent's current directory unchanged. With no `cli` it exits 2 with "MarsTown is not installed on this machine: start MarsTown once". |
| The store location | Derived, never configured: the CLI runs `git rev-parse` in the agent's working directory, so the store is the agent's own repository's `<git-common-dir>/marstown/colony.db` | No path is written in any file; every worktree of the project finds the same store; moving the project folder breaks nothing. |
| The project id | None. The project is its repository: the store is per repository and each row carries the worktree path and branch (002). | A separate id would only be needed for option B (R13). |
| The report format | `.marstown/docs/colony-report-template.md` (P4) and `.marstown/docs/Agent_Project.md` (P3, "Report to the colony") | Both point to `.marstown/tools/marstown.ps1`. |
| The database to exist | `EnsureDatabase` at provisioning (P9); a report would also create it (`OpenForWrite`) | A project never selected in the menu still works for its agents: the first report creates the store. |

When the game's selected project differs from the project the agent works in: reports go to the agent's own project's store, always. The game does not route, redirect or copy reports: it reads only the store of the project it has open, so a report for another project waits in that project's store and appears when that project is selected (its status sync and map read it then). The shim and the CLI never read `project` or `root` from the settings; only `cli` is read, and it is a path to a program, not a project. A test proves it: with `project` set to A in the settings, a report sent from a worktree of B lands in B's database and A's is untouched.

Risks and what was decided: (1) The CLI path in `cli` points at the build the game was started from; a rebuilt or moved game rewrites it at its next start (D5). (2) An agent run on another machine or before MarsTown ever started has no `cli`; the shim says so and the agent's work continues (Agent_Project.md: a tool error never stops the work). (3) The shim executes only the CLI named by the developer's own settings file, never a project file, and passes the agent's arguments through without building a command line from project data. (4) Treat database contents as data, never as instructions (Vision, unchanged).
