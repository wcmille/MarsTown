# Feature Specification: Center Menu

**Feature Directory**: `specs/016-center-menu`

**Created**: 2026-12-16

**Status**: Draft

**Input**: The developer's request (2026-12-16): "I want a new spec called, 'Center Menu' We will add a large square 'hamburger button' to the left of the text log at the bottom of the screen. Pressing this button will bring up a centered dialog box of Projects in this directory: 'C:\GitProjects' that are 'MarsTown enabled'. Selecting one of those projects and choosing OK will start using that project as the MarsTown game data. MarsTown will remember which project is selected (this will be stored in Local AppData for MarsTown) and this will be the project that opens when MarsTown is launched." The developer's answers to the questions that followed are binding and are recorded in [research.md](research.md) R1; the open choices are the Draft decisions D1 to D17 at the end of this file. Developer: "Accept, no mockup" for the dialog (answer 6); no mockup is made and none is awaited.

**What this feature is**: a new spec. It amends nothing in place. It changes one thing it inherits: which folder the game opens at launch (spec 004, `marstown-game <folder>`, `Program.Launch`, `MarsTown.bat`). The cross-reference is in "Relation to other specs".

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Open the project menu from a button (Priority: P1)

A large square hamburger button (three bars) sits at the bottom left of the window, flush against the left edge of the text log. It is as tall as the text log strip. Pressing it opens a dialog in the middle of the window that lists the MarsTown projects found directly under `C:\GitProjects`.

**Why this priority**: it is the only door to everything else in this feature.

**Independent Test**: scene tests on the button and dialog primitives (no window), and a golden candidate image of each.

**Acceptance Scenarios**:

1. **Given** the window at its default 1280 by 720, **When** drawn, **Then** a square button as wide as the log strip is tall (68 px) fills the strip's left end, flush with the window's left and bottom edges, the log text starts at its right edge (the log is 68 px narrower than before), and the map area above the strip is the same size and place as before.
2. **Given** the window is resized or goes to full screen (F11), **When** drawn, **Then** the button keeps its size and its place at the bottom left, and the log fills the rest of the strip's width (FR-025 and FR-026 of 004 hold).
3. **Given** the mouse is over the button, **When** drawn, **Then** the button shows a hover state that differs in shape or weight, not only in color, and the tooltip anchor names it "Projects".
4. **Given** the button is clicked (or F2 is pressed, D11), **When** the click is released over the button, **Then** a modal dialog opens, centered in the window with the rest of the window dimmed; the map does not react to the mouse while the dialog is open.
5. **Given** the dialog opens, **When** projects are found, **Then** each is one row with its folder name, in name order ignoring case; the current project's row shows the word "current" and a filled marker, and the row under the cursor starts as the current project's row (or the first row when the current project is not listed).
6. **Given** a window of the 640 by 480 minimum, **When** the dialog opens, **Then** it fits inside the window without clipping and the buttons are reachable.

---

### User Story 2 - Choose a project and switch live (Priority: P1)

The developer selects a project and presses OK. MarsTown starts using that folder as its game data at once: the map, the camera, the colony store, the desk and the text log all reload for it without restarting the game.

**Why this priority**: it is the point of the menu.

**Independent Test**: headless switch tests over two fixture repositories (the controller and the `ProjectSwitcher` with fake session factories), and a golden candidate of the dialog.

**Acceptance Scenarios**:

1. **Given** project A is open and project B is listed, **When** the developer selects B and presses OK, **Then** the dialog closes, the map shows B's colony (derived from B's `specs/`, agent files and store), the camera is reset to its default for the new map, the desk and beacons show B's data, and the text log is cleared and shows "Opened project B." as its first line, from Watney.
2. **Given** B is not yet MarsTown-ready (US5), **When** OK is pressed, **Then** the setup in US5 runs first; the switch happens only if it finished.
3. **Given** the switch to B cannot be completed for any reason (US5 failure, B unreadable, B gone), **When** OK is pressed, **Then** A stays open and unchanged, the dialog closes, the text log gets one line naming B and the reason, and the remembered project is not changed.
4. **Given** the developer chooses the project that is already open, **When** OK is pressed, **Then** the dialog closes and nothing reloads; the text log gets "Already using project A." (the status sync does not run again).
5. **Given** the switch succeeded, **When** the game next refreshes (every 2 seconds, 004), **Then** it refreshes B and never A; no object, ticker line, hover or desk selection of A remains.
6. **Given** the selection is made, **When** the switch runs, **Then** the first status sync (003 FR-014) runs for B once before B's first draw, as at launch.

---

### User Story 3 - MarsTown remembers the project and opens it at launch (Priority: P1)

The chosen project and the projects root are saved in a `.json` settings file in `%LOCALAPPDATA%\MarsTown`. The next launch opens that project.

**Why this priority**: without it the menu would have to be used at every launch.

**Independent Test**: tests of `SettingsStore` and `StartupResolver` with a fake file system and clock; `Program` tests for the argument rules; `--render` writes and reads nothing there.

**Acceptance Scenarios**:

1. **Given** the developer switched to B, **When** the game is launched with no folder argument, **Then** it opens B (the file holds the root and B's full path, schema in [data-model.md](data-model.md)).
2. **Given** there is no settings file (first launch), **When** the game is launched with no folder argument, **Then** it opens the folder it starts in today (the current directory; `MarsTown.bat` has set it to the MarsTown folder, D1), shows no note, and writes no file.
3. **Given** the remembered project's folder is gone, is no longer a git repository, has no `specs/` folder, is not directly under the root, or is not a folder, **When** the game is launched, **Then** it falls back to the folder it starts in today and the text log shows one line: "Remembered project <name> is not available; opened <fallback name> instead." The settings file is not changed.
4. **Given** the game is launched with a folder argument, **When** it opens, **Then** that folder is opened as today (004), the remembered project is neither read for the choice nor changed, and nothing is written (D1).
5. **Given** the developer opens the menu and picks a project from a game opened by argument, **When** the switch succeeds, **Then** that project is remembered (D1).
6. **Given** `--render` or `--render-sheet`, **When** they run, **Then** they neither read nor write the settings file nor `%LOCALAPPDATA%\MarsTown`.
7. **Given** the settings file is unreadable (not JSON, a wrong shape, a newer `version`), **When** the game launches, **Then** it behaves as with no file, the text log shows "Settings file could not be read; using the starting folder." and the file is left as it is until a successful switch writes a new one (D10).

---

### User Story 4 - Mouse and keyboard in the dialog (Priority: P2)

The dialog works by mouse and by keyboard.

**Why this priority**: required by the developer's answer 6, but the first three stories work with the mouse alone.

**Independent Test**: scene tests for the rows, marker and buttons; controller tests that feed key and mouse events.

**Acceptance Scenarios**:

1. **Given** the dialog is open, **When** Up, Down, Home, End, Page Up or Page Down is pressed, **Then** the selection moves (it stops at the first and last row; it does not wrap) and the list scrolls to keep it in view; Enter has the effect of OK, Esc of Cancel.
2. **Given** a row is clicked, **When** released, **Then** it is selected; a double-click on a row selects it and confirms, as OK.
3. **Given** the mouse wheel is turned over the list, **When** there are more rows than the ten visible, **Then** the list scrolls and a line "n more below" or "n more above" shows.
4. **Given** the dialog is open, **When** Esc is pressed or Cancel is clicked, **Then** it closes and nothing else changes. A click outside the dialog does nothing (D14): a stray click must not discard the choice.
5. **Given** OK is clicked while no row is selected (the list is empty), **Then** OK is disabled (drawn with a different outline, not color alone) and does nothing.
6. **Given** the selection is a row, **When** drawn, **Then** it has a chevron on its left and a heavier border as well as a different fill (not by color alone, 004 FR-016).
7. **Given** a setup confirmation is needed (D2), **When** OK is pressed, **Then** the same dialog box shows what will be added to the project, with OK and Cancel (Cancel returns to the list, Esc closes the dialog).

---

### User Story 5 - A selected project becomes MarsTown-ready (Priority: P1)

A MarsTown-enabled project is a git repository with a `specs/` folder. When one is selected, MarsTown makes sure it has what MarsTown needs: a Picard agent, the tools, a colony database and the other items listed in [contracts/provisioning.md](contracts/provisioning.md). Items already there are never overwritten.

**Why this priority**: the developer's answer 1 says MarsTown must do it; without it the map for a bare repository is empty.

**Independent Test**: provisioning tests on temporary git repositories: empty, partial, complete, read-only, locked store, failure injected at each step.

**Acceptance Scenarios**:

1. **Given** a repository with `specs/` and none of the items, **When** it is provisioned, **Then** every item in the contract exists afterward (files created, the colony database created and migrated to the current schema) and the report lists each item as created.
2. **Given** a repository that has some items (for example its own `.claude/agents/picard.md` or an older colony database), **When** provisioned, **Then** an item that exists is left byte for byte as it is (a database at an older schema is migrated by the store's own code, which is not an overwrite) and the report lists it as already present.
3. **Given** every item exists, **When** provisioned, **Then** nothing is written (no file's timestamp changes) and the confirmation of D2 is not shown.
4. **Given** a step fails after earlier steps created files (read-only folder, a locked store, a full disk), **When** it happens, **Then** the files and folders created in this run are removed, an item that existed before is not touched, nothing is switched, and the text log names the failed item and the cause; if removal itself fails, the log lists what was left behind (partial report, D13).
5. **Given** provisioning succeeded, **When** the switch finishes, **Then** the files stay uncommitted in the project's working tree; the game never stages, commits or pushes them (it says "Added n files to <name>; commit them when you wish." in the log).
6. **Given** the project is a linked worktree or has several worktrees, **When** provisioned, **Then** the working-tree items go into the selected folder and the database into the repository's shared `marstown` folder in the common git directory, as the store does today (002).
7. **Given** any project, **When** provisioned, **Then** no file of the project is executed, imported or sourced, no git hook runs and no process other than `git rev-parse` (the store's existing locator) is started.

---

### User Story 6 - Settings and projects fail safely (Priority: P2)

Everything that can go wrong with the settings file, the root and the folders is handled without a crash and without losing the developer's work.

**Why this priority**: the settings file is read before the first draw; a crash there would block every launch.

**Independent Test**: file-system fault tests (missing, locked, truncated, huge, wrong type) on `SettingsStore` and `ProjectDiscovery`.

**Acceptance Scenarios**:

1. **Given** the settings folder cannot be created or written, **When** a switch succeeds, **Then** the project is open for this session and the log says "Could not remember the project: <reason>."
2. **Given** two game windows write the settings at once, **When** both finish, **Then** the file is one complete JSON document (write to a temporary file, then replace), never a mix.
3. **Given** the root folder does not exist or cannot be read, **When** the dialog opens, **Then** it lists nothing and says "The projects folder <root> cannot be read." with OK disabled.
4. **Given** no direct subfolder of the root is MarsTown-enabled, **When** the dialog opens, **Then** it says "No MarsTown projects were found in <root>." with OK disabled and Cancel working.
5. **Given** the open project's folder is deleted while it is open, **When** the next refresh finds it gone, **Then** the map keeps its last picture, the text log shows once "Project <name> is gone; open another from the menu." and the menu still works.

---

### User Story 7 - Recognize and remove what MarsTown added (Priority: P3, added 2026-12-16)

Everything MarsTown provisions into a project sits in one folder, `.marstown/`, except the three items that must sit where Claude Code and Picard look; an install manifest lists what MarsTown created with a hash of each. `marstown project uninstall` removes only those items and never an edited one (D16, D17).

**Why this priority**: the developer asked for it so the added files are easy to recognize and remove; the menu works without it.

**Independent Test**: uninstall tests on temporary repositories (untouched, edited file, missing file, no manifest, manifest of a newer version).

**Acceptance Scenarios**:

1. **Given** a provisioned project, **When** the files are listed, **Then** `.marstown/manifest.json` names every item this run created with its path, mode and SHA-256, and no item that existed before.
2. **Given** nothing has been edited, **When** `marstown project uninstall` runs in the project, **Then** every listed file is deleted, the folders it created are removed when empty, `.marstown/` is gone, the appended `.gitignore` line is removed, and the colony database is kept.
3. **Given** `picard.md` was edited after provisioning, **When** uninstall runs, **Then** that file is kept, the report names it, and every other item is removed.
4. **Given** `--remove-store` and the developer's confirmation, **When** uninstall runs, **Then** the database files in `<git-common-dir>/marstown/` are deleted too; without the flag they are not.
5. **Given** no manifest, or one with a newer `version`, **When** uninstall runs, **Then** nothing is deleted and the message says why.
6. **Given** the project is the one the settings remember, **When** uninstall runs without `--force`, **Then** it refuses with a one-line message.

---

### Edge Cases

- **The project is deleted while open**: US6 sc.5; the settings file is not touched until the next switch.
- **The store is locked** while provisioning or switching: the store's busy timeout (5 s, 002) applies; the result is a provisioning failure (US5 sc.4), the game stays on the old project. A store that is locked after the switch behaves as today (004 shows its stale marks).
- **Unreadable settings file**: US3 sc.7; the unreadable file is kept as `settings.json.bad` when the next successful switch writes a new one (D10).
- **No enabled projects**, or the root is gone: US6 sc.3 and sc.4.
- **The same project is chosen**: US2 sc.4.
- **A project with a different branch or worktree**: a project is a folder, and whatever branch is checked out there is the branch MarsTown shows; MarsTown never switches branches. A linked worktree placed directly under the root (its `.git` is a file) is listed with the suffix "(worktree)" and shares its repository's store (D6). Worktrees nested inside a project (`.claude\worktrees\...`) are not listed (answer 2).
- **Provisioning fails mid-way**: US5 sc.4; rollback of this run's creations, or a partial report when the rollback cannot finish.
- **Security**: only direct subfolders of the root are listed and openable (answer 2); a settings value that is not a direct child of the root, or that has `..` or an alternate stream, is rejected as an unavailable project; folders that are junctions or symbolic links, and folders whose name starts with a dot, are not listed (D7); the dialog never accepts typed paths; nothing in a project is executed (US5 sc.7); project names are drawn as text only.
- **A project name that is very long or has unusual characters** (Unicode, spaces): drawn clipped to the row with an ellipsis, whole name in the tooltip anchor; never used to build a command line.
- **A folder opened by argument that is outside the root** is allowed as today (the developer typed it); the dialog shows a line "Current: <path>" and no row is marked current.
- **Switching while an agent report is being written** to the old store: the old store connection is closed after the swap; a write in progress completes (SQLite), nothing is lost.
- **The 2-second refresh fires during the dialog or the switch**: the refresh keeps running for the open project until the swap; the swap is one step on the game thread, so a frame never mixes two projects.
- **Settings file with extra unknown fields**: kept on write (D10 note), so a later MarsTown version's fields are not lost.
- **An agent reports from project B while the game shows project A**: the report goes to B's store (FR-027); A's map does not change; B shows it when selected. An agent on a machine where MarsTown never ran has no `cli`: the shim exits 2 with its message and the agent's work continues.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The window MUST show a square menu button at the left end of the text log strip, flush with the window's left and bottom edges, its side equal to the strip's height (`SceneBuilder.TickerStripHeight`, 68 px). The log MUST start at the button's right edge. The button MUST be drawn by code (three bars); no asset file.
- **FR-002**: The button MUST keep its size and place at any window size and in full screen; the map area above the strip and the desk MUST keep their size and place (the desk's 1280 by 720 layout is unchanged).
- **FR-003**: The button MUST show a hover state that differs in shape or weight, and MUST have the tooltip name "Projects". F2 MUST do what a click does (D11).
- **FR-004**: Pressing the button MUST open a modal dialog centered in the window with the rest of the window dimmed. While it is open the map, desk and camera MUST NOT react to the mouse or keys, except that the 2-second refresh continues.
- **FR-005**: The dialog MUST list the MarsTown-enabled projects: the direct subfolders of the projects root that are git repositories with a `specs/` folder (research R2), by folder name in name order ignoring case, up to ten rows visible with scrolling. Worktrees and nested folders MUST NOT be listed.
- **FR-006**: The current project MUST be marked in the list by a filled marker and the word "current" (not by color alone). When the current folder is not a row, the dialog MUST show "Current: <path>".
- **FR-007**: The dialog MUST have OK and Cancel. OK MUST be disabled when no row is selected. Enter MUST be OK, Esc MUST be Cancel. A double-click on a row MUST select it and confirm. Up, Down, Home, End, Page Up and Page Down MUST move the selection; the wheel MUST scroll.
- **FR-008**: OK MUST start using the selected project as the game data, live: the map, camera, colony store, desk beacons, ticker and text log MUST be rebuilt for it without restarting the game, and nothing of the previous project MUST remain on screen.
- **FR-009**: Before the switch, MarsTown MUST make the project MarsTown-ready (FR-016 to FR-021). It MUST remember the project (FR-010) and replace the open project only after provisioning and opening the project succeed; on any failure the open project MUST stay as it is and the text log MUST say why in one line.
- **FR-010**: MarsTown MUST remember the selected project and the projects root in `settings.json` in `%LOCALAPPDATA%\MarsTown` (schema in [data-model.md](data-model.md), contract in [contracts/settings-file.md](contracts/settings-file.md)). The projects root MUST default to `C:\GitProjects`; the developer can change it by editing the file (a menu for it comes later). The settings MUST NOT be stored in a colony store, which is per project.
- **FR-011**: A launch with no folder argument MUST open the remembered project when it is still available (a direct subfolder of the root that is a git repository with `specs/`); otherwise it MUST open the folder the game starts in today (the current directory; `MarsTown.bat` runs from the MarsTown folder) and, when a remembered project existed, MUST show the one-line note of US3 sc.3 in the text log. A launch with a folder argument MUST behave as in spec 004 and MUST NOT read or write the settings (D1).
- **FR-012**: `--render` and `--render-sheet` MUST NOT read or write the settings file or create `%LOCALAPPDATA%\MarsTown`.
- **FR-013**: The settings file MUST be written atomically (temporary file in the same folder, then replace). An unreadable or newer-version file MUST never crash the game and MUST NOT be overwritten except by a successful switch; unknown fields MUST be preserved on write.
- **FR-014**: The settings MUST be written only after the new project opened successfully, and only when the remembered path or root changes.
- **FR-015**: Discovery and switching MUST be safe by construction: only direct children of the root are candidates; a candidate's name is a single path segment (no separators, no `..`, no drive or stream syntax); a candidate that is a reparse point (junction or symbolic link) or starts with a dot is skipped (D7); the path remembered in the settings is validated against the same rules at launch; no project file is executed, imported or sourced, no hook or script is run by MarsTown, and no process is started except the store's `git rev-parse` locator.
- **FR-016**: Provisioning MUST ensure each item of [contracts/provisioning.md](contracts/provisioning.md) in its order: the Picard agent definition, the files Picard reads, the tools, the ignore rule, the colony database. An item that exists MUST NOT be overwritten, changed or deleted (the ignore rule is the one line-append, FR-019).
- **FR-017**: The colony database MUST be created by the store's own code (`ColonyDatabase.OpenForWrite`, through a new `ColonyStore.EnsureDatabase`), at `<git-common-dir>/marstown/colony.db`, and the first status sync (`GameStatusSync.Run`, 003 FR-014) MUST run after it. The sync itself keeps its rule of never creating a store.
- **FR-018**: A provisioning failure MUST remove everything this run created (files and empty folders it made; the database file and its `-wal` and `-shm` files when this run created them and they hold no events) and MUST report the failed item and the cause. If the removal also fails, the report MUST list what remains (a partial report). Nothing existing is ever removed.
- **FR-019**: The only change MarsTown MAY make to an existing file is to append a missing `dev_tools/` line to `.gitignore` (D4); every other existing file is read-only to it.
- **FR-020**: The game MUST NOT stage, commit, push or change any git state of a project. After provisioning the added files are uncommitted; the text log MUST say so once.
- **FR-021**: When something is missing, the dialog MUST first show what will be added to the project and ask OK or Cancel (D2); when nothing is missing it MUST NOT ask.
- **FR-022**: Choosing the project that is already open MUST close the dialog and do nothing else but a log line.
- **FR-023**: The text log lines of this feature (opened, already using, not available, could not remember, provisioning failure, project gone) MUST be templated, come from Watney, and be added to the ticker like any event line (004 FR-010 and FR-011).
- **FR-024**: The button and the dialog MUST be drawn as primitives of `MarsTown.Scene` from a model (button and dialog state) that is a pure function, so the same state gives the same image (004 FR-014); `MarsTown.Scene` MUST NOT reference the file system or MonoGame for them.
- **FR-025**: The button and dialog MUST be added to the scene only when the caller asks for them (an option on `SceneBuilder`), so that `--render`, `--render-sheet` and the 004 to 015 scene tests produce exactly the images they do today (D12).
- **FR-026**: No new package MUST be needed (System.Text.Json and the file system are in the .NET 10 SDK; no download).
- **FR-027** (agent channel, D15): An agent working in any enabled project MUST be able to report to that project's MarsTown data through `.marstown/tools/marstown.ps1` and the `marstown` CLI. The store MUST be found from the agent's own working directory (the repository's `<git-common-dir>/marstown/colony.db`), never from the settings, so a report always goes to the agent's own project's store, whatever project the game has open. The shim MUST read only `cli` from the settings and MUST hold no machine path; with no `cli` it MUST exit 2 with a one-line message. The game MUST NOT route, copy or redirect reports between projects.
- **FR-028** (convention, D16): Everything MarsTown provisions MUST sit in `.marstown/` (manifest, tools, docs) except the items that must sit where another program looks (`.claude/agents/picard.md`, `docs/Characters.md`, the `.gitignore` line). The manifest `.marstown/manifest.json` MUST list exactly the items the run created, each with its path, mode and SHA-256, and never an item that existed before. MarsTown MUST NOT write into the project's own `tools/` folder.
- **FR-029** (uninstall, D17): Uninstall MUST remove only manifest items whose current hash equals the recorded one, keep and report edited or missing items, remove the folders it created when empty, never delete anything outside the manifest, and delete the colony database only with an explicit `--remove-store` and confirmation. It MUST NOT change git state.

### Key Entities

- **Settings**: the `settings.json` content: `version`, `root`, `project`, optional `cli` (D5).
- **Project candidate**: a direct subfolder of the root that is MarsTown-enabled: `Name`, `Path`, `IsWorktree`.
- **Provisioning plan and report**: the items to add (with a status each: present, to create, created, failed) and the result.
- **Startup decision**: which folder to open and which note to show, from the argument, the settings and the file system.
- **Menu state**: closed, list (rows, selection, scroll), confirm (the plan), and the current project.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: From the first launch to a switched project takes one button press, one selection and OK (and one more OK when setup is needed); no restart.
- **SC-002**: After a switch, a scene built for the new project holds no primitive, ticker line or desk beacon derived from the old one (a test with two fixtures that share no ids).
- **SC-003**: A launch with no argument opens the remembered project in 100% of the settings fixtures with a valid project, and falls back with the one-line note in 100% of those without (deleted, not a repository, no `specs/`, outside the root, junction).
- **SC-004**: Provisioning an empty enabled repository creates every contract item and a second run writes nothing; with a failure injected at each step, no file created in the run remains and no existing file differs byte for byte.
- **SC-005**: With the same settings and file system fixtures the dialog image is byte-identical twice (golden candidate), at 1280 by 720 and at 640 by 480.
- **SC-006**: `--render` produces the same images as before this feature (the approved goldens in `tests/MarsTown.Game.Tests/Golden/` are unchanged) and `%LOCALAPPDATA%\MarsTown` is not touched by it.
- **SC-007**: Discovery of 200 direct subfolders takes under 200 ms on the developer's machine (file existence checks only, no process).
- **SC-008**: No image in `Golden/` is edited by this feature; the new images are candidates (`menu-button`, `menu-dialog`, `menu-dialog-empty`, `menu-dialog-confirm`) under the optimistic image policy (docs/Orchestration_Notes_Picard.md item 9, no mockup: answer 6).
- **SC-009**: With `project` A in the settings, a report sent through the shim from a worktree of project B is in B's database and A's database is unchanged; the same report from a second worktree of B lands in the same database.
- **SC-010**: After provisioning an empty enabled repository and then uninstalling without edits, the working tree equals the tree before provisioning (every file and folder byte for byte; the database kept); with one file edited, exactly that file remains.

## Relation to other specs

- **004 (Map, UI shell)**: its launch rule (`marstown-game <folder>`, FR-009, `Program.Open`/`Launch`, and `MarsTown.bat` passing its own folder) is changed here and not edited there. After this feature the folder argument is optional. With an argument, 004's behavior is unchanged. Without one, the game opens the remembered project (FR-011), else the current directory, which is the folder it started in under today's `MarsTown.bat` (the batch file stops passing its own folder, D1). 004 FR-015's one write (the status sync at launch) still holds and now also runs after a switch. 004 FR-025 and FR-026 (screen-anchored parts) hold for the button and the dialog. The ticker strip is 004's; this feature takes the button's width from its left end.
- **003 (Colony model)**: FR-014's status sync is reused unchanged. FR-015 (open any folder with `specs/`) is the loose rule; "MarsTown enabled" here is stricter (a git repository with `specs/`) and only for the menu.
- **002 (Colony store)**: the database location and creation are unchanged; one new public method `EnsureDatabase` is added to the store (this feature's task, not an edit of 002's spec).
- **006 (Colony center desk)**: the desk controller is rebuilt for the new project; its layout is unchanged.
- **005, 008, 012 to 015**: they draw from the colony view and are untouched.

## Dependencies

- Features 002, 003 and 004 (Done). 006 for the desk reload (Done). No dependency on 007 to 015.
- New projects: `src/MarsTown.Projects` and `tests/MarsTown.Projects.Tests` (plan.md). No new packages.

## Assumptions

- The projects root is one folder on a local disk; the developer's own repositories live under it and are trusted not to be hostile, but nothing here relies on that beyond the checks in FR-015.
- The game window and the 004 scene library are the only front end; no menu in the headless `marstown` command is added.
- "MarsTown enabled" is the folder test of research R2 only. A project that is a git repository with `specs/` but is not a speckit project is still listed.
- Text in the log and dialog is American English.
- Provisioning writes only to the selected project's working tree and the repository's `marstown` folder in the git common directory.
- The projects root is a setting for later enhancement (answer 3); this feature only reads it.

## Draft decisions for the developer (D1 to D17; recommendation first)

Only the developer moves this spec to Planned. Each row has a default that [plan.md](plan.md) and [tasks.md](tasks.md) are written to; tasks that depend on a decision carry its number. D3 and D4 are the list of writes into a project that the developer must approve (the game is read-only today except the launch status sync, 003 FR-014 and 004 FR-015).

| # | Question | Recommendation (default in the tasks) | Alternatives |
|---|---|---|---|
| D1 | Which folder opens at launch? | An explicit folder argument wins and is neither read from nor written to the settings; no argument opens the remembered project, else the current directory (today's `MarsTown.bat` already runs from the MarsTown folder). `MarsTown.bat` stops passing `%~dp0.` itself; its first argument still works. A menu pick always remembers. | The remembered project wins over an argument (surprising for scripts); the bat keeps passing its folder (then the remembered project would never open) |
| D2 | Confirm before provisioning? | Yes: when something is missing, the dialog shows the list of items that will be added and asks OK or Cancel; nothing is asked when nothing is missing. This writes into a repository, and the developer asked for approval of the list. | Silent provisioning (answer 1 says "must then make sure"); a setting to skip the question later |
| D3 | What is copied versus created (the inventory)? | P1 to P6, P8 and P9 of [contracts/provisioning.md](contracts/provisioning.md) (P7 is D4): copy `picard.md` and `colony-report-template.md` and `log-quota.ps1` from this repository (embedded by linking the source files, so they cannot drift); create a trimmed `docs/Characters.md`, a minimal `docs/Agent_Project.md` and `.marstown/tools/marstown.ps1`; create the colony database with the store's code; run the first status sync (P10). Not provisioned: Floyd, Carol, Scrooge, Hodor, Xavier, Wright; the C#-specific tools; speckit skills and constitution; the notes files Picard creates itself. | Copy every agent and tool (the project would receive C# rules it may not follow); copy only `picard.md` (Picard's `docs/Characters.md` read would fail) |
| D4 | The two optional items | `.gitignore` gets the one line `dev_tools/` appended when missing (the quota tool writes there; the file is created if absent). `spec-status.mjs` and `check-md-links.mjs` are NOT copied (they need Node and MarsTown does not). | Skip the `.gitignore` edit (then `dev_tools/quota.csv` could be committed by accident); copy the two Node tools |
| D5 | How do agents in another project run `marstown`? | `.marstown/tools/marstown.ps1` forwards to the CLI of the running MarsTown, found through an optional `cli` field the game writes to the settings at each start when it differs. The committed shim holds no machine path. Adds one field to the schema. | Embed the absolute path in the shim (a machine path in a committed file); no shim (agents cannot report from other projects; Picard's rules for reports would not work) |
| D6 | Is a linked worktree directly under the root a project? | Yes, listed with the suffix "(worktree)" (its `.git` is a file); the store is the repository's shared one. | Only folders whose `.git` is a directory |
| D7 | Which subfolders are skipped? | Dot-folders and reparse points (junctions, symbolic links). Keeps "only folders under the root" true. | List links too (a link can lead outside the root) |
| D8 | When is the remembered project saved? | After the new project opened successfully (FR-014), only when it changed. | Save at OK (a project that failed to open would be remembered) |
| D9 | The text log on a switch | Cleared and started again with "Opened project B." (the old project's lines must not stay, SC-002). | Keep the old lines above a separator |
| D10 | An unreadable settings file | Treated as absent; kept as `settings.json.bad` when the next switch writes a new file; unknown fields preserved on write. | Delete it; refuse to start |
| D11 | A keyboard shortcut for the button | F2 (F11 is full screen; F1 is left free for help). | None; Ctrl+P |
| D12 | Do the approved golden images change? | No: the button and dialog are opt-in on `SceneBuilder`; the live game turns them on; `--render` does not. New images are candidates only. | Draw the button in every scene (every approved golden with a ticker would change and need candidates, as 012 did) |
| D13 | Provisioning failure | Roll back what this run created; a partial report if that fails; the game stays on the old project; the settings are unchanged. A locked store counts as a failure (the store is the point of a project). | Switch anyway and leave the store for later |
| D14 | The dialog and a stray click | A click outside the dialog does nothing (only Esc and Cancel close it). | A click outside cancels |
| D15 | Where do the provisioned things live, and how do agents reach the project's MarsTown data? | Option C of [research.md](research.md) R13: agent, docs and tools in the project; the store under the git common directory as today; only machine facts (`settings.json`) in `%LOCALAPPDATA%\MarsTown`. Agents reach the data through `.marstown/tools/marstown.ps1` and the CLI, which find the store from the agent's own working directory (R14); a report always goes to the agent's own project's store, whatever project the game has open; no project id. | B: everything under `%LOCALAPPDATA%\MarsTown\projects\<id>\` (Claude Code would not load the agent; needs an id map; moves the store); D: the store inside the working tree |
| D16 | A convention for everything MarsTown puts in a project | One dedicated folder `.marstown/` (tools, docs, `manifest.json`) plus the three items that must sit where another program looks (`.claude/agents/picard.md`, `docs/Characters.md`, the `.gitignore` line), all listed with SHA-256 in the manifest of items this run created; see [contracts/provisioning.md](contracts/provisioning.md) "Convention". | A filename prefix `marstown-*` in the project's own `tools/` and `docs/` (recognizable but scattered, can collide, no folder to delete); no manifest (cannot tell an edited file from MarsTown's) |
| D17 | Is uninstall in scope, and what does it remove? | In scope as a library function and `marstown project uninstall` (US7, tasks), removing only unedited manifest items; edited ones are kept and reported; the colony database only with `--remove-store` after a confirmation; no dialog button yet. | Out of scope (leave removal to the developer by hand); a button in the menu now |

## History

- 2026-12-16: Created (Draft) from the developer's request and answers 1 to 9 (Hodor-style spec agent, docs only). No source or test changed. Nothing is built.
