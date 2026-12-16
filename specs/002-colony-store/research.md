# Research: Colony Store

All items resolved; none left as NEEDS CLARIFICATION.

## R1 Database technology
- **Decision**: SQLite through `Microsoft.Data.Sqlite`, WAL mode, `busy_timeout` 5000 ms.
- **Rationale**: Single file, no server, no network, no API key; supports CHECK constraints, triggers and views, which are exactly how the spec wants malformed reports rejected and events kept append-only, including for direct inserts (FR-013). WAL allows several writers (serialized) and concurrent readers (Edge Case: two agents at once).
- **Alternatives**: LiteDB or JSON files (no triggers or constraints; direct insert could not be validated); SQL Server LocalDB (heavier, server process); a plain append-only JSONL file (no constraints, no views).

## R2 Location of the database
- **Decision**: `<git-common-dir>/marstown/colony.db`, found with `git rev-parse --git-common-dir` run from the current directory (resolved to an absolute path).
- **Rationale**: Every worktree of a clone resolves to the same common dir (FR-001); being inside `.git` it is local and never committed (spec assumption). Fails clearly outside a repository (FR-017).
- **Alternatives**: A file in the working tree (differs per worktree, would be committed by accident); `%APPDATA%` (one store for many repos, wrong key).

## R3 Where validation lives
- **Decision**: Rules live in SQL (CHECK constraints and BEFORE INSERT triggers using `json_valid`, `json_extract`), and the C# `ReportValidator` pre-checks the same rules to give friendly messages naming the problem. A test asserts the two agree on a table of cases.
- **Rationale**: FR-013 requires a direct insert to meet the same constraints; FR-005 requires messages naming the problem; FR-006 forbids AI.
- **Alternatives**: C#-only validation (direct insert unprotected); SQL-only (SQLite constraint messages are poor, though triggers can `RAISE(ABORT, 'message')`, which is used as the backstop).

## R4 Append-only
- **Decision**: BEFORE UPDATE and BEFORE DELETE triggers on `events` raise ABORT. The tools expose no update or delete.
- **Rationale**: FR-007, SC-005. A test compares row bytes before and after.
- **Alternatives**: Permissions (SQLite has none); convention only (not enforceable).

## R5 Template versioning
- **Decision**: Integer `template_version`, starting at 1, stored in its own column and also kept inside the stored JSON. The accepted set is in a table `template_versions`. Reading with an older tool: rows with a higher version are skipped and listed in a `skipped` array in the query result.
- **Rationale**: Spec FR-004 and the Edge Case on newer versions.
- **Alternatives**: Semantic version strings (no need yet).

## R6 "On this" semantics and expiry
- **Decision**: Views compute "latest event per (agent, feature)" and "latest event per agent". On-this = latest event for that agent and feature is not `done` and `recorded_at` is less than the expiry age old (an age equal to the expiry is expired). Expiry is read from `settings` at query time (default 30 minutes).
- **Rationale**: Matches US4 scenarios 1-4. Done by view so any front end gets the same answer.
- **Alternatives**: Materialized state table (violates append-only/derived principle); locks or claims (heavier, out of scope).

## R7 Concurrency
- **Decision**: One short transaction per insert (`BEGIN IMMEDIATE`), WAL, busy timeout. Event id is `INTEGER PRIMARY KEY AUTOINCREMENT`.
- **Rationale**: Two simultaneous reports are both stored and ordered by id.
- **Alternatives**: Application-level file lock (unneeded).

## R8 Command shape
- **Decision**: One console app named `marstown` (assembly name; `marstown.exe`), subcommands `report` and `query`, JSON text in (argument `--json`, a file via `--file`, or standard input) and JSON out on stdout. Hand-parsed arguments; no CLI framework dependency.
- **Rationale**: FR-012; two subcommands do not justify a package. Later MCP tools call the library, not the process.
- **Alternatives**: System.CommandLine (pre-release churn, larger surface).

## R9 Test approach
- **Decision**: Fixture repo built with real `git init` and `git worktree add` in a temp directory; a script is a list of steps (report from worktree X, query from Y) with expected JSON compared structurally; timestamps are injected through an `IClock` so expiry tests are deterministic.
- **Rationale**: FR-018, vision "one scenario harness". Real git avoids mocking the common-dir behavior that matters.
- **Alternatives**: Faking git (would hide the exact feature being tested).

## R10 Stored text is data
- **Decision**: All SQL uses parameters; no stored text is ever evaluated, shelled out or used as a path or command. Results emit text as JSON strings.
- **Rationale**: FR-014, US6.
