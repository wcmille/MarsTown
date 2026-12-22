# Feature Specification: Center Menu

**Feature Directory**: `specs/016-center-menu`

**Created**: 2026-12-16

**Status**: In progress (2026-12-21): slices 1 and 2, FR-034 (fast click, T055, T056) and FR-035 (P14, P15) built; owed: a live Claude Code check of the hooks (owed from T046), the developer's walk (T039), the fast click by hand (T057), the menu image candidates (T041), the decision on the manifest update

**Input**: The developer's request (2026-12-16): "I want a new spec called, 'Center Menu' We will add a large square 'hamburger button' to the left of the text log at the bottom of the screen. Pressing this button will bring up a centered dialog box of Projects in this directory: 'C:\GitProjects' that are 'MarsTown enabled'. Selecting one of those projects and choosing OK will start using that project as the MarsTown game data. MarsTown will remember which project is selected (this will be stored in Local AppData for MarsTown) and this will be the project that opens when MarsTown is launched." The developer's answers to the questions that followed are binding and are recorded in [research.md](research.md) R1; the open choices are the decisions D1 to D18 at the end of this file. Developer: "Accept, no mockup" for the dialog (answer 6); no mockup is made and none is awaited.

**Amended 2026-12-16 (developer decisions, binding)**: goal "get Starcross to be viewable through MarsTown without damaging Starcross or doing anything bespoke for Marstown (or making poor choices)"; "Starcross has no database, and it doesn't have the agent tools"; "We can add new files, but I don't want you to make the manual fixes. We need some kind of automated process so that we can make other repo's MarsTown ready." Result: provisioning is an automated, idempotent command usable on any repository (User Story 8, FR-030 to FR-033), it adds NEW FILES ONLY and never edits, appends to or replaces an existing file (D3, DECIDED), and it is the first slice, built before the menu (tasks.md). Where an older line below says otherwise (the `.gitignore` append, copying `picard.md` or `Characters.md` when missing), this paragraph and D3 govern.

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
7. **Given** a press and release on the button too short to span two frames (amended 2026-12-18), **When** handled, **Then** the dialog opens.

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

A MarsTown-enabled project is a git repository with a `specs/` folder. When one is selected, MarsTown makes sure it has what MarsTown needs: a Picard agent, the tools, a colony database and the other items listed in [contracts/provisioning.md](contracts/provisioning.md). Items already there are never overwritten, edited or appended to (D3, new files only). The same process runs from the command line first (User Story 8).

**Why this priority**: the developer's answer 1 says MarsTown must do it; without it the map for a bare repository is empty.

**Independent Test**: provisioning tests on temporary git repositories: empty, partial, complete, read-only, locked store, failure injected at each step.

**Acceptance Scenarios**:

1. **Given** a repository with `specs/` and none of the items, **When** it is provisioned, **Then** every item in the contract exists afterward (files created, the colony database created and migrated to the current schema) and the report lists each item as `created` (or `needs-manual` where FR-031 says so).
2. **Given** a repository that has some items (for example its own `.claude/agents/picard.md`, `docs/Characters.md` or `.claude/settings.local.json`, or an older colony database), **When** provisioned, **Then** an item that exists is left byte for byte as it is (a database at an older schema is migrated by the store's own code, which is not an overwrite) and the report lists it as `skipped` (a settings file that exists is `needs-manual`, FR-031).
3. **Given** every item exists, **When** provisioned, **Then** nothing is written (no file's timestamp changes), every item is `skipped` and the confirmation of D2 is not shown.
4. **Given** a step fails after earlier steps created files (read-only folder, a locked store, a full disk), **When** it happens, **Then** the files and folders created in this run are removed, an item that existed before is not touched, nothing is switched, and the text log names the failed item and the cause; if removal itself fails, the log lists what was left behind (partial report, D13). Every result line uses the FR-031 vocabulary (`failed` for the item that stopped the run).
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
4. **Given** no direct subfolder of the root is a git repository, **When** the dialog opens, **Then** it says "No git projects were found in <root>." with OK disabled and Cancel working.
5. **Given** the open project's folder is deleted while it is open, **When** the next refresh finds it gone, **Then** the map keeps its last picture, the text log shows once "Project <name> is gone; open another from the menu." and the menu still works.

---

### User Story 7 - Recognize and remove what MarsTown added (Priority: P3, added 2026-12-16)

Everything MarsTown provisions into a project sits in one folder, `.marstown/`, except the items that must sit where Claude Code, Gemini / Antigravity and Picard look (`.claude/agents/picard.md`, `docs/Characters.md`, `.claude/settings.local.json`, `.agents/skills/picard-orchestration/SKILL.md` and `GEMINI.md`, all created only when absent); an install manifest lists what MarsTown created with a hash of each. `marstown project uninstall` removes only those items and never an edited one (D16, D17).

**Why this priority**: the developer asked for it so the added files are easy to recognize and remove; the menu works without it.

**Independent Test**: uninstall tests on temporary repositories (untouched, edited file, missing file, no manifest, manifest of a newer version).

**Acceptance Scenarios**:

1. **Given** a provisioned project, **When** the files are listed, **Then** `.marstown/manifest.json` names every item this run created with its path, mode and SHA-256, and no item that existed before.
2. **Given** nothing has been edited, **When** `marstown project uninstall` runs in the project, **Then** every listed file is deleted, the folders it created are removed when empty, `.marstown/` is gone, and the colony database is kept (no existing file was ever changed, so there is nothing to restore).
3. **Given** `picard.md` was edited after provisioning, **When** uninstall runs, **Then** that file is kept, the report names it, and every other item is removed.
4. **Given** `--remove-store` and the developer's confirmation, **When** uninstall runs, **Then** the database files in `<git-common-dir>/marstown/` are deleted too; without the flag they are not.
5. **Given** no manifest, or one with a newer `version`, **When** uninstall runs, **Then** nothing is deleted and the message says why.
6. **Given** the project is the one the settings remember, **When** uninstall runs without `--force`, **Then** it refuses with a one-line message.

---

### User Story 8 - Make any repository MarsTown-ready by one command (Priority: P1, FIRST SLICE, added 2026-12-16)

The developer (or a script) runs `marstown project provision <folder>` on any git repository with `specs/`, with no manual step. The command adds only what is missing, as new files; it changes nothing that exists; running it again changes nothing. `--check` lists what it would do and writes nothing. `marstown project uninstall` (User Story 7) undoes it. The menu's OK (slice 2) calls the same library.

**Why this priority**: the developer's goal is to open other repositories (Starcross is the first) in MarsTown without hand edits or anything bespoke; the menu is useful only for projects that are ready.

**Independent Test**: provisioning tests on temporary git repositories (bare, partial, complete, with and without a settings file, read-only, failure injected at each step) and a CLI test of the output lines and exit codes; no window needed.

**Acceptance Scenarios**:

1. **Given** a git repository with `specs/` and none of the MarsTown items (the Starcross case: it has its own agents and `docs/Characters.md`, no store and no reporting tool), **When** `marstown project provision <folder>` runs, **Then** the colony database exists, the report tool and hook files exist under `.marstown/`, the hook settings file exists, the Gemini / Antigravity files exist (FR-035), `.marstown/manifest.json` lists exactly the files created, each existing file is byte for byte unchanged, and each line of the output is one result of FR-031.
2. **Given** the command has run, **When** it runs again, **Then** nothing is written (no timestamp changes), every item is `skipped`, and the exit code is 0.
3. **Given** `--check`, **When** it runs, **Then** it prints the same lines with `would-` before each result and writes nothing (not even the settings folder or the database); its exit code is 0.
4. **Given** the target already has `.claude/settings.local.json` (or `.claude/agents/picard.md`, `docs/Characters.md`), **When** provisioned, **Then** the file is never opened for writing; the hook settings file is reported `needs-manual` with the exact text to add (FR-031); the others are `skipped`.
5. **Given** `dev_tools/` is not git-ignored in the target, **When** provisioned, **Then** the result says so as `needs-manual` with the exact line to add to `.gitignore`, and `.gitignore` is not touched. `.marstown/` need not be ignored and gets no result of its own (developer, 2026-12-16, T054).
6. **Given** a step fails, **When** it happens, **Then** FR-018 applies (rollback of this run's files, `failed` line, exit code 1).
7. **Given** a folder that is not a git repository or has no `specs/`, **When** provisioned, **Then** nothing is written, the output says why, and the exit code is 2.
8. **Given** an agent of the target project (one with a definition file in the target's `.claude/agents/`) starts and stops after provisioning, **When** the hooks run, **Then** a `started` and a `done` report for that agent reach the target project's own store with no change to the agent's file (FR-032); a machine without MarsTown or an agent without a definition file is silently ignored and never blocks the agent.
9. **Given** a repository that uses the status word `Implemented`, **When** it is opened in MarsTown, **Then** those specs read as Planned (spec 003 amendment, tasks T058 and T059), the text shown verbatim.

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
- **FR-005** (amended 2026-12-16, developer: "we could show all the projects, with an icon to the left of any project that wasn't ready, and then those things are run the first time it is opened"): The dialog MUST list every git repository that is a direct subfolder of the projects root, by folder name in name order ignoring case, up to ten rows visible with scrolling. Each row has one of three states, shown by a mark and a word, not by color alone: **ready** (no mark), **needs setup** (a setup icon to the left of the name and the words "needs setup": a git repository with `specs/` that is missing the manifest or the database), and **no specs yet** (grayed, the words "no specs yet", cannot be selected). Direct-child linked worktrees are listed with the suffix "(worktree)" per D6; nested folders and nested worktrees (such as `.claude\worktrees\...`) MUST NOT be listed. Choosing OK on a needs-setup row always shows the confirmation of FR-021, then runs the provisioning of User Story 5 and opens the project.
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
- **FR-016**: Provisioning MUST ensure each item of [contracts/provisioning.md](contracts/provisioning.md) in its order: the Picard agent definition, the files Picard reads, the tools, the Gemini / Antigravity files (FR-035), the ignore rule, the colony database. An item that exists MUST NOT be overwritten, changed, appended to or deleted. Provisioning adds NEW FILES ONLY (D3, DECIDED 2026-12-16).
- **FR-017**: The colony database MUST be created by the store's own code (`ColonyDatabase.OpenForWrite`, through a new `ColonyStore.EnsureDatabase`), at `<git-common-dir>/marstown/colony.db`, and the first status sync (`GameStatusSync.Run`, 003 FR-014) MUST run after it. The sync itself keeps its rule of never creating a store.
- **FR-018**: A provisioning failure MUST remove everything this run created (files and empty folders it made; the database file and its `-wal` and `-shm` files when this run created them and they hold no events) and MUST report the failed item and the cause. If the removal also fails, the report MUST list what remains (a partial report). Nothing existing is ever removed.
- **FR-019** (replaces the 2026-12-16 morning text, D3 and D4 as decided): MarsTown MUST NOT change any existing file of a project, including `.gitignore` and `.claude/settings*.json`. If `dev_tools/` is not git-ignored (`.marstown/` need not be, T054), or a settings file exists that cannot receive the hooks, the result MUST report it as `needs-manual` with the exact text to add, and MUST do nothing about it.
- **FR-020**: The game MUST NOT stage, commit, push or change any git state of a project. After provisioning the added files are uncommitted; the text log MUST say so once.
- **FR-021**: When something is missing, the dialog MUST first show what will be added to the project and ask OK or Cancel (D2); when nothing is missing it MUST NOT ask. The list MUST name the hook script and the hook settings file and say in plain words that they make the project's agents report to MarsTown automatically (D18); Cancel creates nothing.
- **FR-022**: Choosing the project that is already open MUST close the dialog and do nothing else but a log line.
- **FR-023**: The text log lines of this feature (opened, already using, not available, could not remember, provisioning failure, project gone) MUST be templated, come from Watney, and be added to the ticker like any event line (004 FR-010 and FR-011).
- **FR-024**: The button and the dialog MUST be drawn as primitives of `MarsTown.Scene` from a model (button and dialog state) that is a pure function, so the same state gives the same image (004 FR-014); `MarsTown.Scene` MUST NOT reference the file system or MonoGame for them.
- **FR-025**: The button and dialog MUST be added to the scene only when the caller asks for them (an option on `SceneBuilder`), so that `--render`, `--render-sheet` and the 004 to 015 scene tests produce exactly the images they do today (D12).
- **FR-026**: No new package MUST be needed (System.Text.Json and the file system are in the .NET 10 SDK; no download).
- **FR-027** (agent channel, D15): An agent working in any enabled project MUST be able to report to that project's MarsTown data through `.marstown/tools/marstown.ps1` and the `marstown` CLI. The store MUST be found from the agent's own working directory (the repository's `<git-common-dir>/marstown/colony.db`), never from the settings, so a report always goes to the agent's own project's store, whatever project the game has open. The shim MUST read only `cli` from the settings and MUST hold no machine path; with no `cli` it MUST exit 2 with a one-line message. The game MUST NOT route, copy or redirect reports between projects. HOW the project's existing agents come to report, with no edit to any existing file, is FR-032 (D18).
- **FR-028** (convention, D16): Everything MarsTown provisions MUST sit in `.marstown/` (manifest, tools, docs) except the items that must sit where another program looks (`.claude/agents/picard.md`, `docs/Characters.md`, `.claude/settings.local.json`, `.agents/skills/picard-orchestration/SKILL.md` and `GEMINI.md`, each created only when absent). The manifest `.marstown/manifest.json` MUST list exactly the items the run created, each with its path, mode and SHA-256, and never an item that existed before. MarsTown MUST NOT write into the project's own `tools/` folder.
- **FR-029** (uninstall, D17): Uninstall MUST remove only manifest items whose current hash equals the recorded one, keep and report edited or missing items, remove the folders it created when empty, never delete anything outside the manifest, and delete the colony database only with an explicit `--remove-store` and confirmation. It MUST NOT change git state.

- **FR-030** (command, first slice): `marstown project provision <folder> [--check] [--json]` MUST make the folder MarsTown-ready by creating missing items (FR-016) with no manual step, MUST be idempotent (a second run writes nothing), MUST work on any git repository with `specs/` and MUST contain nothing specific to one project (no repository name in code or templates). `--check` MUST write nothing at all. `marstown project uninstall [<folder>] [--remove-store] [--force]` is FR-029. The library behind them, `ProjectProvisioner`, is the one the menu's OK calls in slice 2. The command also records its own `cli` path in the settings file (MarsTown's own file, D5) when it differs, so the report shim works before the game has ever run; `--check` does not.
- **FR-031** (results vocabulary): every item of a run MUST end in exactly one of these results, printed one per line as `<result> <id> <path> <detail>` (and as an array with `--json`): `created` (a new file written by this run, listed in the manifest); `skipped` (the target exists, left untouched, with the reason `exists`); `needs-manual` (MarsTown will not change an existing file, or must not guess; `detail` is the exact text to add and the file to add it to, so the developer can do it by hand); `failed` (the step errored; `detail` is the cause; the run stopped and FR-018 rolled back). `--check` prints `would-create`, `would-skip` and `would-need-manual` (never `failed`). Exit code: 0 when no item failed (`needs-manual` is not a failure), 1 when an item failed, 2 when the folder is unusable or the tool errs.
- **FR-032** (agent channel for existing agents, D18): The report path MUST be reached without editing any existing agent file or project doc. Provisioning MUST create `.marstown/tools/marstown-hook.ps1` and `.claude/settings.local.json` (only when absent) with `SubagentStart` and `SubagentStop` hooks that call the hook script, which reports `started` and `done` for the agent named in the hook input through `.marstown/tools/marstown.ps1`. The hook script MUST report only for an agent that has a definition file `.claude/agents/<name>.md` in the project, MUST always exit 0 and never write to standard output that Claude Code would read as a decision, and MUST do nothing when MarsTown is not installed. When `.claude/settings.local.json` already exists MarsTown MUST NOT merge into it: the result is `needs-manual` with the exact JSON to add.
- **FR-033** (the first slice stands alone): Slice 1 (User Story 8, User Story 7, FR-016 to FR-019, FR-027 to FR-032, and the settings store, of which slice 1 uses only the `cli` field: tasks T004 to T009) MUST be built and usable before any menu, dialog or live switch exists (tasks.md, slice 1).
- **FR-034** (amended 2026-12-18, developer): The menu button MUST open the dialog on a fast click, including a press and release between two frames.
- **FR-035** (amended 2026-12-20, developer: follow Starcross patterns): Provisioning MUST also install the Gemini / Antigravity files when absent, reusing the shared `.claude/agents/` definitions without duplicating them: `.agents/skills/picard-orchestration/SKILL.md` (P14, with parent folders under P8) and a minimal `GEMINI.md` (P15) pointing to it. Because Claude Code's `.claude/settings.local.json` hooks do not run in Gemini, P14 MUST explain how to report explicitly through `.marstown/tools/marstown.ps1 report`. Both follow D3 (new files only: an existing file is `skipped` and never opened for writing) and D16 (listed in `.marstown/manifest.json` when created).

### Key Entities

- **Settings**: the `settings.json` content: `version`, `root`, `project`, optional `cli` (D5).
- **Project candidate**: a direct subfolder of the root that is a git repository: `Name`, `Path`, `IsWorktree`, `Setup` (`Ready`, `NeedsSetup`, `NoSpecs`).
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
- **SC-011**: On a copy of a repository shaped like Starcross (git, `specs/`, its own `.claude/agents/*.md`, `docs/Characters.md` and `.gitignore` with `dev_tools`, no store, no settings file, `Implemented` statuses), the command ends with every existing file byte for byte unchanged (`git status` shows only new, untracked files, and no modified one), and the colony opened over it lists a building for each spec with no `status-unrecognized` warning.
- **SC-012**: Two runs in a row: the second writes nothing (`--check` after the first prints only `would-skip` and `would-need-manual` lines; no file timestamp changes).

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
- "Ready" is the folder test of research R2 plus the manifest and the database; every git repository is listed (amended 2026-12-16). A git repository with `specs/` that is not a speckit project is still selectable.
- Text in the log and dialog is American English.
- Provisioning writes only to the selected project's working tree and the repository's `marstown` folder in the git common directory.
- The projects root is a setting for later enhancement (answer 3); this feature only reads it.

## Decisions (D1 to D18; D3, D15, D16 and D18 DECIDED, D2 decided, D4 superseded, the rest Draft; recommendation first)

Only the developer moves this spec to Planned. For slice 1 the developer said on 2026-12-16 that provisioning is to be built (see History); the status line stays Draft for slice 2. Each row has a default that [plan.md](plan.md) and [tasks.md](tasks.md) are written to; tasks that depend on a decision carry its number. D3 and D4 were the list of writes into a project that the developer had to approve (approved 2026-12-16 as new files only) (the game is read-only today except the launch status sync, 003 FR-014 and 004 FR-015).

| # | Question | Recommendation (default in the tasks) | Alternatives |
|---|---|---|---|
| D1 | Which folder opens at launch? | An explicit folder argument wins and is neither read from nor written to the settings; no argument opens the remembered project, else the current directory (today's `MarsTown.bat` already runs from the MarsTown folder). `MarsTown.bat` stops passing `%~dp0.` itself; its first argument still works. A menu pick always remembers. | The remembered project wins over an argument (surprising for scripts); the bat keeps passing its folder (then the remembered project would never open) |
| D2 | Confirm before provisioning? | Yes: when something is missing, the dialog shows the list of items that will be added and asks OK or Cancel; nothing is asked when nothing is missing. This writes into a repository, and the developer asked for approval of the list. | Silent provisioning (answer 1 says "must then make sure"); a setting to skip the question later |
| D3 | **DECIDED 2026-12-16 (developer): approved as NEW FILES ONLY.** What is copied versus created (the inventory)? | P1 to P6, P8 and P9 of [contracts/provisioning.md](contracts/provisioning.md) (P7 is D4): copy `picard.md` and `colony-report-template.md` and `log-quota.ps1` from this repository (embedded by linking the source files, so they cannot drift); create a trimmed `docs/Characters.md`, a minimal `docs/Agent_Project.md` and `.marstown/tools/marstown.ps1`; create the colony database with the store's code; run the first status sync (P10). Not provisioned: Floyd, Carol, Scrooge, Hodor, Xavier, Wright; the C#-specific tools; speckit skills and constitution; the notes files Picard creates itself. **Decided: provisioning never edits, appends to or replaces an existing file in the target project. An existing `picard.md`, `Characters.md` or other target is skipped and reported; this supersedes "copy if missing" being allowed to touch anything that exists and supersedes D4's append.** | Copy every agent and tool (the project would receive C# rules it may not follow); copy only `picard.md` (Picard's `docs/Characters.md` read would fail) |
| D4 | **SUPERSEDED by D3 (2026-12-16): no `.gitignore` edit.** The two optional items | ~~`.gitignore` gets the one line `dev_tools/` appended when missing~~ (superseded: if `dev_tools/` or `.marstown/` is not ignored, the result reports `needs-manual` with the line and does nothing). Struck text: `.gitignore` gets the one line `dev_tools/` appended when missing (the quota tool writes there; the file is created if absent). `spec-status.mjs` and `check-md-links.mjs` are NOT copied (they need Node and MarsTown does not). | Skip the `.gitignore` edit (then `dev_tools/quota.csv` could be committed by accident); copy the two Node tools |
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
| D15 | **DECIDED 2026-12-16 (developer): approved as recommended (mix).** Where do the provisioned things live, and how do agents reach the project's MarsTown data? | Option C of [research.md](research.md) R13: agent, docs and tools in the project; the store under the git common directory as today; only machine facts (`settings.json`) in `%LOCALAPPDATA%\MarsTown`. Agents reach the data through `.marstown/tools/marstown.ps1` and the CLI, which find the store from the agent's own working directory (R14); a report always goes to the agent's own project's store, whatever project the game has open; no project id. | B: everything under `%LOCALAPPDATA%\MarsTown\projects\<id>\` (Claude Code would not load the agent; needs an id map; moves the store); D: the store inside the working tree |
| D16 | **DECIDED 2026-12-16 (developer): approved as recommended (`.marstown/` plus manifest).** A convention for everything MarsTown puts in a project | One dedicated folder `.marstown/` (tools, docs, `manifest.json`) plus the five items that must sit where another program looks (`.claude/agents/picard.md`, `docs/Characters.md`, `.claude/settings.local.json`, and as amended 2026-12-20 in FR-035: `.agents/skills/picard-orchestration/SKILL.md` and `GEMINI.md`; D3 removed the `.gitignore` line), all created only when absent and listed with SHA-256 in the manifest of items this run created; see [contracts/provisioning.md](contracts/provisioning.md) "Convention". | A filename prefix `marstown-*` in the project's own `tools/` and `docs/` (recognizable but scattered, can collide, no folder to delete); no manifest (cannot tell an edited file from MarsTown's) |
| D17 | Is uninstall in scope, and what does it remove? | In scope as a library function and `marstown project uninstall` (US7, tasks), removing only unedited manifest items; edited ones are kept and reported; the colony database only with `--remove-store` after a confirmation; no dialog button yet. | Out of scope (leave removal to the developer by hand); a button in the menu now |
| D18 (DECIDED 2026-12-16, developer: "we can do the hook file if we notify the user and they accept") | How do the target project's EXISTING agents report to the colony with no edit to any existing file? (research R15) | Hooks in a NEW `.claude/settings.local.json`: `SubagentStart` and `SubagentStop` call `.marstown/tools/marstown-hook.ps1`, which reports `started` and `done` for an agent that has a definition file in the project, automatically, with no agent cooperation; if the settings file already exists the result is `needs-manual` with the JSON to add (never merged). Progress, question and finding reports stay with agents that choose to send them; the hook gives presence and completion only. Several event names and input fields are TO VERIFY AT BUILD (a spike task, T-S1). | (a) a new `.claude/rules/marstown.md` rule file telling every agent to report (depends on agents obeying; no completion guarantee); (c) a new agent file only (does not reach the existing agents); hooks in a committed `.claude/settings.json` (shared with the team, and a hook that needs a local install would fail for others) |

## History

- 2026-12-21: Hodor built FR-034 (T055, T056, T060): the window's left-click routing moved from `MapWindow` into `ProjectMenu.Click`, fed by 004's input queue; `MenuFastClickTests` shows a press and release between two updates opens the dialog, red on a stub and again with the queue path broken. T059 recorded the red evidence for P14 and P15 (entries removed: 6 tests red; template text changed: `EmbeddedTemplateTests` red). Owed: T057 (fast-click by hand in the window), T039, T041, the live hook check and the manifest decision.
- 2026-12-20: Amended after the developer's request to also install the Gemini / Antigravity files following the Starcross pattern (no `.gemini/` folder; reuse `.claude/agents/`). Added FR-035, contract rows P14 (`.agents/skills/picard-orchestration/SKILL.md`) and P15 (`GEMINI.md`), parent folders `.agents`, `.agents/skills`, `.agents/skills/picard-orchestration` under P8, and task T058. Built and verified with `MarsTown.Projects.Tests` (`Category!=Slow`: 203 passed).
- 2026-12-18: Amended after the developer's decision that the hamburger button must open the menu on a fast click (FR-034, US1 sc.7, tasks T055 to T057; documents only).
- 2026-12-16: Created (Draft) from the developer's request and answers 1 to 9 (Hodor-style spec agent, docs only). No source or test changed. Nothing is built.
- 2026-12-16: Amended after the developer's decisions ("get Starcross to be viewable through MarsTown without damaging Starcross or doing anything bespoke for Marstown"; "Starcross has no database, and it doesn't have the agent tools"; "We can add new files, but I don't want you to make the manual fixes. We need some kind of automated process so that we can make other repo's MarsTown ready."). D3 approved as NEW FILES ONLY (no edit, append or replace of an existing file; D4's `.gitignore` append superseded; existing files skipped and reported); D15 (mix) and D16 (`.marstown/` plus manifest) approved as recommended; the other decisions stay Draft. Added: User Story 8, FR-030 to FR-033, SC-011 and SC-012, D18 (the agent channel by hooks, research R15), the result vocabulary created, skipped, needs-manual, failed. tasks.md is reordered into two slices; slice 1 (the automated provisioning command, with uninstall) may be built now. Picard sets the status Planned for slice 1 only, on the developer's words above; this spec's status stays Draft until the developer accepts slice 2 (button, dialog, live switch). Spec 003 gets the matching vocabulary amendment (`Implemented`, T058 and T059). No source changed.
- 2026-12-16: D18 decided by the developer: the hook file (P12, P13) is created only after the user is notified and accepts. In the menu, the confirmation of FR-021 lists the hook script and the settings file by name and says in plain words that they make agents report automatically; Cancel creates nothing. For the command `marstown project provision`, the `--check` output is the notice and running without `--check` is the acceptance. Hook items T046-T048 are unheld; the spike T046 still needs one throwaway Claude Code session.
- 2026-12-16: Amended after the developer's words ("I don't want to remember a command or type something on the command line. Instead of showing 'MarsTown ready' projects, we could show all the projects, with an icon to the left of any project that wasn't ready, and then those things are run the first time it is opened?" then "That's fine." to the recommendations: ask once before setup, list every git repository, gray out those without `specs/`). FR-005, FR-021 and the project candidate changed; the command stays as the engine behind the dialog. Slice 2 is Planned. D2 is decided (ask once).
- 2026-12-16: Slice 1 built by Hodor except the hook items: `MarsTown.Projects` (settings store, `ProjectProvisioner` plan, apply, rollback, manifest, uninstall, templates and the report shim `.marstown/tools/marstown.ps1`), `ColonyStore.EnsureDatabase` and `SchemaOnDisk`, and `marstown project provision <folder> [--check] [--json]` and `marstown project uninstall`. Tasks T001, T003 to T009, T018 to T026d, T049 to T053 ticked; T023, T024, T049 and T052 were built without their P12 and P13 parts, which T048 now owes. T046 (the hook spike) is BLOCKED: there is no Claude Code CLI on this machine's PATH, so it cannot run headless; a throwaway repository with one agent `tester`, a hook stub that logs its standard input to `.marstown/tools/hook-input.log` and the contract's `.claude/settings.local.json` was prepared in Hodor's scratchpad for the developer to run one session in (ask the agent tester to run). T047 and T048 wait for it. Deviations: the manifest is updated (not only created) when a later run creates an item, so uninstall can remove it (contract P11 says so; D3 forbids editing project files, and the manifest is MarsTown's own record: a decision for the developer); folders are manifest items (mode `Folder`) so uninstall removes only folders it made; the command runs the first status sync itself after a successful apply, so `MarsTown.Projects` does not reference `MarsTown.Colony`; `ColonyStore.SchemaOnDisk` is a second new store method (the plan needs the schema state without migrating); `--remove-store` is confirmed by `yes` on standard input. Read-only dry run on Starcross: 16 lines, `would-skip` for its own `.claude`, `docs`, `picard.md` and `Characters.md`, `would-create` for the `.marstown/` files, the manifest and the colony database, `would-need-manual` for `add to .gitignore: .marstown/` (its `.gitignore` already ignores `dev_tools`); Starcross unchanged (same file count, `git status` empty).
- 2026-12-16: Developer: "Those don't have to be gitignored." The `.marstown/` ignore check is dropped: FR-019, US8 sc.5 and contract row P7 now check only `dev_tools/` (it holds the quota log). `.marstown/` may be committed by the project, so a git worktree or fresh clone gets the report command. Code and tests change in task T054 (slice 2 Hodor). Setup never edits `.gitignore`.
- 2026-12-16: Slice 2 built by Hodor on branch hodor/016-slice2-menu: discovery of every git repository under the root with its setup state (ready, needs setup, no specs yet), the startup resolver and the menu log lines, the menu button, the shifted log and the project dialog as scene primitives (off by default, so no approved image changed), the controller, the live switch (check, plan, confirmed setup, status sync, new session, swap, settings, log lines), the window wiring with F2, the optional folder argument, and MarsTown.bat no longer passing its own folder. Also T054 (the ignore check covers only dev_tools/) and the hook items P12 and P13 (T047, T048): the spike T046 was replaced by the documentation lookup (research R15), the hook command is PowerShell with -EncodedCommand so it runs the same through Git Bash and PowerShell, an existing hook script is skipped and an existing settings file is needs-manual and never read. Deviations: the game records the cli path at launch only when the settings file is valid (US3 sc.2 forbids writing a file at first launch), and the first menu switch writes it; the game references the CLI project so marstown.dll sits beside the game; MapSession and the desk hold no resource to dispose, so the old session is dropped, not disposed; the controller takes clicks already filtered by the window (press and release at one place) instead of separate MouseDown and MouseUp. Five image candidates are in tests/MarsTown.Game.Tests/Golden/candidates/ (menu-*). Owed: a live Claude Code session with a subagent (and one in a linked worktree), the developer's walk T039 and the candidates' promotion T041.
