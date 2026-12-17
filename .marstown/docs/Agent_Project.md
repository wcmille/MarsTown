# Project facts for the agents

MarsTown added this file. It says how the agents report their work so MarsTown can show it. Add this project's own facts (its main branch, how to build and test it) to the project's own documents, not here.

## Every run

- No downloads without the developer's approval. Never push, and never merge into the main branch. In an isolated worktree, commit on your own branch and report its name.
- Stay in the files the brief gives you. If you must touch another, keep it to the smallest edit and say so in the report.
- Park questions in the report and keep working.

## Report to the colony

MarsTown shows the agents at work from reports in the colony store. Every named agent reports through the `marstown` command so the game can show it. Format and kinds: [colony-report-template.md](colony-report-template.md).

- Run it from the project folder (or any of its worktrees) as `powershell -NoProfile -File .marstown/tools/marstown.ps1 report` and pipe the JSON report on standard input from Windows PowerShell: `$report | powershell -NoProfile -File .marstown/tools/marstown.ps1 report`. Use `template_version` 2, `actor` `agent`, your agent name, and the `feature` (spec folder) you work on.
- Report `started` when you begin a spec, `progress` after each finished task or round (with `detail.tasks_done`: the count of ticked tasks in your spec's `tasks.md`, so the game can show your floors before the merge), `question` or `decision_request` when you wait on a decision, and `done` when you stop. A report expires after 30 minutes, so send `progress` at least that often during long work.
- A report that is rejected exits 1: fix it and send it again. A tool error (exit 2, for example "MarsTown is not installed on this machine") never stops your work: say so in your report.
- The store is local and shared by all worktrees. Never edit the database by hand and never put secrets in a report.
- A bug hunter reports each hunt's bugs as one `bug_found` with `template_version` 2: `detail.count` and `detail.bugs` (an `id` and `description` for each, and `test` once the bug has one). Each bug shows as an alien.
- It then reports `test_result` (`detail.source` `agent`, `detail.outcome` `ok`): `red` when a bug's test is written and fails, naming the bug in `detail.results[].bug` if the report did not give the test, and `green` when it passes. Commit each fix, then report its `green` result with `commit` set to the output of `git rev-parse HEAD`.
- Name each test by its full name, as the test results file gives it; the game matches tests by that exact name.
- A reviewer reports each improvement it suggests as one `suggestion`, and an auditor each inconsistency it finds as one `finding`, with `template_version` 2: `detail.id`, `detail.title` and, for a finding, `detail.needs_decision` true when the developer must decide.
- When a suggestion or finding is dealt with, report `resolved` with `detail.ref` set to its `id` and `agent` set to the agent that raised it.
- The quota log tool is `.marstown/tools/log-quota.ps1`; it writes to `dev_tools/quota.csv` in the main checkout.
