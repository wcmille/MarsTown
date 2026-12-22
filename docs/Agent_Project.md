# Project facts for the agents

What the agents need to know about this project. To use the agents in another project, rewrite this file.

## Project

- MarsTown: a gamified visualizer of building software; a C# desktop app for Windows only. The main branch is `main`.
- Read before working: `.specify/memory/constitution.md`. Everything is built Red-Green TDD: a test is written and seen to fail before the code.
- Specs are in `specs/`; the table is `specs/README.md` and the order is `specs/roadmap.md` (create them with the first spec). Agents never edit `docs/Quality_CSharp.md`.
- The solution is `MarsTown.sln`: projects are in `src/`, tests in `tests/`, and the local-model scripts in `agent-lab/`.

## Every run

These hold for every agent and every run unless the brief says otherwise; the brief does not repeat them.

- No slow tests: run tests through `tools/check.ps1 -Only <name>`, or with the filter `Category!=Slow`. List the slow tests your change makes owed.
- No downloads. Never push, and never merge into `main`. In an isolated worktree, commit on your own branch and report its name.
- Stay in the files the brief gives you. If you must touch another, keep it to the smallest edit and say so in the report.
- Other agents may be building at the same time: one build or test chain at a time, one project at a time. Leave the whole suite to the orchestrator.
- A refactor keeps the output identical. Pin the behavior first and show that the pin can fail, by breaking the old code on purpose and reverting it.
- When several copies of you run at once, do not edit your notes file: write lessons to `docs/lessons/<your name>/<yyyy-mm-dd>-<topic>.md` (format in `docs/lessons/README.md`), one file per run. Picard or Xavier folds them into the notes.
- A project that uses this code base keeps its own results. Nothing made for another project (findings, run reports, logs, quota rows) is stored in this repository: the agent-lab scripts write to `docs/agent-lab/` in the project they are pointed at.
- Qwen (`agent-lab/`) takes 25 to 30 GB of video memory, so only one instance runs at a time, and nothing else uses the GPU while it runs.
- Park questions in the report and keep working.
- Report in about 30 lines: branch and commits, red and green evidence, checks run, what is owed, what you left and why, decisions needed, lessons. Give complexity figures from `tools/complexity.py`, not by hand.

## Report to the colony

MarsTown shows the agents at work from reports in the colony store. Every named agent reports through the `marstown` command so the game can show it. Format and kinds: `docs/colony-report-template.md`.

- Run it as `powershell -NoProfile -File .marstown/tools/marstown.ps1 report` and pipe the JSON report on standard input from Windows PowerShell: `$report | powershell -NoProfile -File .marstown/tools/marstown.ps1 report`. Use `template_version` 2, `actor` `agent`, your agent name, and the `feature` (spec folder) you work on.
- Report `started` when you begin a spec, `progress` after each finished task or round (with `detail.tasks_done`: the count of ticked tasks in your spec's `tasks.md`, so the game can show your floors before the merge), `question` or `decision_request` when you wait on a decision, and `done` when you stop. A report expires after 30 minutes, so send `progress` at least that often during long work.
- A report that is rejected exits 1: fix it and send it again. A tool error (exit 2) never stops your work: say so in your report.
- The store is local and shared by all worktrees. Never edit the database by hand and never put secrets in a report.
- Floyd reports each hunt's bugs as one `bug_found` with `template_version` 2: `detail.count` and `detail.bugs` (an `id` and `description` for each, and `test` once the bug has one). Each bug shows as an alien.
- Floyd then reports `test_result` (`detail.source` `agent`, `detail.outcome` `ok`): `red` when a bug's test is written and fails, naming the bug in `detail.results[].bug` if the report did not give the test, and `green` when it passes.
- Commit each fix, then report its `green` result with `commit` set to the output of `git rev-parse HEAD`; the game hides the alien's body when that commit is on main.
- Name each test by its full name, `Namespace.Class.Method`, as the test results file gives it; the game matches tests by that exact name.
- Xavier reports each improvement he suggests as one `suggestion` with `template_version` 2: `detail.id` (unique for Xavier) and `detail.title`. Each open suggestion counts on Xavier's beacon over his review office.
- Scrooge reports each inconsistency he finds as one `finding` with `template_version` 2: `detail.id`, `detail.title`, and `detail.needs_decision` true when the developer must decide. Every open finding counts on his beacon over his audit office; those that need a decision are marked "!" in its list.
- When a suggestion or finding is dealt with, report `resolved` with `detail.ref` set to its `id` and `agent` set to the agent that raised it; any actor may write it. A `resolved` that names nothing open is ignored.

## Tools

Scripts in `tools/`. Run `.ps1` as `powershell -NoProfile -File tools/<name>.ps1`; they use only Windows PowerShell 5.1 features.

- `tools/check.ps1`: restore from the local cache, build `-warnaserror`, format check, fast suite at 4. Prints exit codes, one line per project and the errors of a failed restore, build or format check, and each failing test with its first message line; full logs go to `%TEMP%\marstown-check`. `-Only Core` builds and tests one test project. Without a solution it reports that and passes.
- `tools/tdd_check.ps1`: checks the commits on your branch show test-first work. A commit that changes `src/` needs a test changed in it or an earlier commit of the branch (`tests/` or `*.Tests.ps1`). A `fix:` or `feat:` commit needs a message line `Red: <test that failed first and why it failed>` (a missing member is not a reason). A `refactor:` commit needs `Pinned: <tests and the deliberate break that made one fail>`. Only commits after `tools/tdd_check.since` are judged, on the first-parent line. `-Since <ref> -Head <ref>` checks another branch.
- `tools/new-worktree.ps1 <orchestrator branch>`: merge it, restore from the cache, build.
- `tools/clean-merged.ps1 [-Apply]`: lists merged `worktree-agent-*` worktrees to remove (dry run by default; skips unmerged, dirty and current ones; never `-D`).
- `tools/log-quota.ps1`: appends a row to `dev_tools/quota.csv` (quota used, context, a comment).
- `py tools/complexity.py [--ref REF] [--over N] <file or folder>...`: cyclomatic complexity of the methods over 15, as the CodeMetrics report counts it. It reads the CodeMetrics project at `C:\GitProjects\CodeMetrics`.
- `node tools/check-md-links.mjs <dir>...`: dead relative links in Markdown.
- `node tools/spec-status.mjs`: each spec's status line and open and done task counts.

## Commands

- Fast suite: `dotnet test --filter "Category!=Slow"`
- Slow tests: `dotnet test --filter "Category=Slow"`
- Tests run at parallel 4: `-m:4 -- xUnit.MaxParallelThreads=4`.
- Build and format check: `dotnet build` and `dotnet format --verify-no-changes`.
- Quiet output: `dotnet test ... --nologo -v q --logger "console;verbosity=minimal"`, `dotnet build --nologo -v q` and `git merge --no-stat`.

## Working

- A fresh worktree has no `obj`. Restore from the local cache only (`tools/check.ps1` and `tools/new-worktree.ps1` do), then build. Anything needing a download needs the developer's approval.
- An isolated worktree may start from an old commit: first run `tools/new-worktree.ps1 <orchestrator branch>` (the brief names it).
- One build or test chain per worktree at a time. Start a long command with `run_in_background` and wait for its completion notice; do not write `until grep ... sleep` loops.
- American spelling in every file, docs and comments included.
- Run Python as `py`, never `python`: `python` is a Windows Store stub and can hang at a prompt.
- Edit files with the Edit tool, not `sed -i` or shell appends. After a script edits a file, run `dotnet format --verify-no-changes`.

## Metrics report

- Where CodeMetrics output exists it is the Markdown in `dev_tools/` (`summary.md`, `hotspots.md`, `tests.md`, `functions.md`, `classes.md`, `coupling.md`, `cycles.md`). Start with `summary.md`; it is git-ignored, so in a worktree look in the main checkout. Never open `index.html`. Picard starts metrics runs.
