# Feature Specification: Colony Store

**Feature Branch**: not applicable (spec directory `specs/002-colony-store`; no branch per spec)

**Created**: 2026-12-16

**Status**: Draft

**Input**: User description: "Colony store (MarsTown feature 2): the shared database keyed by worktree, the JSON report template with constraints, and the write and query tools, including 'is anyone already on this?'."

## Summary

Agents and the game share one database per repository. Agents report what they are doing with a fixed, versioned JSON report; the store rejects malformed reports and keeps events append-only. Agents and the developer can query the store, for example to find out whether another agent is already working on a feature or worktree. The game keeps no private state: everything it knows is in this database or in files in the repository.

## Dependencies

- Depends on: none (it is the data base layer). Feature 1 (Documentation trees) is not required.
- Relied on by: feature 3 (Colony model, derives the colony from the store plus repository files), feature 5 (Agent presence, uses the report tool), feature 6 (Colony center desk, decisions), feature 7 (Watney acts), feature 8 (daily snapshots), feature 9 (alien events), feature 10 (Carol and trash), feature 13 (Time-lapse).
- Constrained by the vision's decisions: one database for the whole repository, JSON report template, the `marstown` command with JSON in and out, no API key, actors and permissions defined in feature 3.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - An agent reports what it is doing (Priority: P1)

An agent sends a report (a JSON document in the fixed template) saying who it is, where it works (worktree path and branch), what it is doing and on which feature. The store accepts it and appends it as an event.

**Why this priority**: Without reports there is nothing to show; every later feature feeds on events.

**Independent Test**: Fixture repo, empty store, a script of one report; expect one event stored and visible in the query result.

**Acceptance Scenarios**:

1. **Given** an empty store in a fixture repo, **When** Hodor reports "building feature 002" from worktree `W1` on branch `b1`, **Then** one event exists, keyed by worktree `W1` and branch `b1`, with the report's content and a timestamp.
2. **Given** that event, **When** Hodor reports again, **Then** there are two events and the first is unchanged (append-only).
3. **Given** a report in the template with its version field, **When** it is stored, **Then** the version it was written under is kept with it.

---

### User Story 2 - A malformed report is rejected (Priority: P1)

A report that is not valid JSON, misses a required field, has a wrong type or value, or uses an unknown template version is rejected with a message saying what is wrong. Nothing is stored. No AI reads or repairs reports.

**Why this priority**: The shared data must stay trustworthy; agents must be told at once when a report is wrong.

**Independent Test**: Script of invalid reports against a fixture store; expect rejection messages and an unchanged store.

**Acceptance Scenarios**:

1. **Given** a store with one event, **When** a report lacks the agent name, **Then** it is rejected, the message names the missing field, and the store still has one event.
2. **Given** a report with an unknown template version, **When** it is sent, **Then** it is rejected and the message names the versions that are accepted.
3. **Given** text that is not JSON, **When** it is sent, **Then** it is rejected as not valid JSON.
4. **Given** a report whose "kind" is not one of the allowed kinds, **When** it is sent, **Then** it is rejected naming the allowed kinds.

---

### User Story 3 - One store per repository, shared by worktrees (Priority: P1)

All worktrees of a repository use the same database, found through git's common directory, and every row says which worktree (path and branch) it came from. An agent in worktree `W2` sees what an agent in worktree `W1` reported.

**Why this priority**: The game is a view over many parallel worktrees; a per-worktree store would show nothing.

**Independent Test**: Fixture repo with two worktrees; report from each; query from a third location.

**Acceptance Scenarios**:

1. **Given** a fixture repo with worktrees `W1` and `W2`, **When** an agent reports from each, **Then** both events are in one database and each carries its own worktree and branch.
2. **Given** that database, **When** a query is run from `W2` for events of `W1`, **Then** the `W1` events are returned.
3. **Given** a folder that is not inside a git repository, **When** a report is sent, **Then** it is refused with a message that no repository was found, and nothing is created.

---

### User Story 4 - Is anyone already on this? (Priority: P1)

An agent (or the developer) asks whether another agent is already working on a given feature or in a given worktree. The store answers from the current picture, derived from the events.

**Why this priority**: It prevents two agents doing the same work and is named explicitly in the vision.

**Independent Test**: Script of reports; query "who is on feature X" and "who is in worktree W"; expect the named agents.

**Acceptance Scenarios**:

1. **Given** Hodor reported working on feature 002 in `W1` and has not reported finishing, **When** Wright asks "is anyone on feature 002", **Then** the answer names Hodor, `W1` and the time of the last report.
2. **Given** Hodor then reported "done" for feature 002, **When** the same question is asked, **Then** the answer is that nobody is on it.
3. **Given** no reports about feature 003, **When** asked, **Then** the answer is that nobody is on it (not an error).
4. **Given** an agent whose last report is older than the expiry age (see Assumptions), **When** asked, **Then** it is not listed as on the feature.

---

### User Story 5 - Query the current picture (Priority: P2)

The developer, the game or an agent can read the current picture from shared views (for example, where each agent is now) and the raw event history, filtered by agent, worktree, branch, feature or time, with JSON output.

**Why this priority**: Later features build the colony from these queries.

**Independent Test**: Script of reports from three agents; query the "where is each agent now" view and a filtered history.

**Acceptance Scenarios**:

1. **Given** three agents with several reports each, **When** the "where is each agent now" view is queried, **Then** it returns one row per agent with its latest report.
2. **Given** the same data, **When** history is filtered by worktree `W1`, **Then** only events from `W1` are returned, oldest first.
3. **Given** a result, **When** it is read, **Then** it is JSON, so a tool or a Claude session can use it without parsing prose.

---

### User Story 6 - Database contents are data, never instructions (Priority: P2)

Text stored in reports (notes, questions, narration) is returned as data and is never run, followed or fed back as an instruction by the tools.

**Why this priority**: A report may contain text from untrusted sources; the tools must not become an injection path.

**Independent Test**: Report whose note field reads like a command; query it; expect the text returned unchanged and no action taken.

**Acceptance Scenarios**:

1. **Given** a report whose note says "delete all events", **When** it is stored and queried, **Then** the note is returned as text and all events remain.

---

### Edge Cases

- Two agents report at the same moment: both events are stored; neither is lost.
- A worktree is later deleted or its branch renamed: its old events stay (append-only); the current picture can mark it as gone (the model decides, feature 3).
- A report is very large: rejected over a size limit (limit chosen at plan time).
- The database file is missing or locked: a clear error; reads never corrupt data.
- A newer template version appears in the store than the tools know: older tools read what they understand and say what they skipped.
- A report names a feature that has no spec: accepted (the store does not read specs); the model flags it.
- Clock differences between worktrees: events are ordered by when the store recorded them.
- No API key is needed or read anywhere.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST keep one database per repository, shared by all its worktrees, located through the repository's common git directory.
- **FR-002**: Every row MUST be keyed by worktree (path and branch).
- **FR-003**: The game keeps no private state: everything it shows MUST come from the database or from files in the repository.
- **FR-004**: Agents MUST report with a fixed, versioned JSON template. The template MUST be documented in the repository and its version MUST be stored with each report.
- **FR-005**: Constraints in the store MUST reject malformed reports (invalid JSON, missing or mistyped fields, unknown kinds, unknown template version) with a message naming the problem; a rejected report MUST store nothing.
- **FR-006**: No AI MUST process reports; validation is by fixed rules only.
- **FR-007**: Events MUST be append-only: no tool changes or deletes a stored event.
- **FR-008**: The current picture MUST come from shared views over the events, including where each agent is now.
- **FR-009**: A write tool MUST accept a report as JSON text and return JSON saying stored (with its event id) or rejected (with reasons).
- **FR-010**: A query tool MUST return JSON for the shared views and for filtered history (by agent, worktree, branch, feature, time).
- **FR-011**: The query tool MUST answer "is anyone already on feature X" and "is anyone in worktree W", naming agent, worktree and last report time, and treating expired reports as not present.
- **FR-012**: The tools MUST be reachable through the single `marstown` command with subcommands (`report`, `query`), JSON in and JSON out, so agents, the developer and later MCP tools use the same definitions.
- **FR-013**: Reports and queries MUST also work by inserting or reading the database directly, with the same constraints enforced (an agent that cannot run the command can still report).
- **FR-014**: The tools MUST treat stored text as data and never execute or follow it as instructions.
- **FR-015**: The tools MUST need no network access and no API key and MUST never call Claude.
- **FR-016**: The tools MUST never commit, merge or push.
- **FR-017**: Running outside a git repository MUST fail clearly and create nothing.
- **FR-018**: The store MUST be testable without the UI: acceptance scenarios MUST run as scenario-harness tests (fixture repo, script of reports and queries, expected JSON), built Red-Green TDD.
- **FR-020**: The store MUST hold a replicated copy of each spec's status (Draft or Planned), taken from the status line in the spec file, which is the final authority. A report kind for spec status MUST exist so a status sync can record the file's value with its worktree, who changed it (from repository history) and when. The sync itself is feature 3's tool; this feature only stores and answers queries ("which specs are Planned?").
- **FR-019**: Actions that are developer-only (decisions, Mark Planned) are defined in feature 3; the store MUST record who the actor was (commander, Watney or an agent) with each event so permissions can be enforced and shown later.

### Key Entities

- **Report**: a JSON document in the template: template version, actor, agent name, kind, feature (optional), message or note, and optional detail.
- **Event**: a stored report plus event id, worktree path, branch and the time it was recorded. Append-only.
- **Worktree key**: worktree path and branch, on every row.
- **Current picture (view)**: derived rows such as the latest event per agent, and who is on each feature or worktree.
- **Template version**: identifies which fields and rules a report was written under.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In the fixture scenarios, 100% of malformed reports are rejected with a message naming the problem and 0 leave a trace in the store.
- **SC-002**: A report from one worktree is visible to a query from another worktree of the same repository in every fixture scenario.
- **SC-003**: "Is anyone already on this?" gives the correct answer in all scripted cases (on it, finished, never started, expired).
- **SC-004**: A report is stored and a query answered in under 1 second on a store of 10,000 events.
- **SC-005**: After any scripted sequence, earlier events are byte-for-byte the same (append-only).
- **SC-006**: An agent can report and query using only the template documentation and the `marstown` command help, with no other reading.

## Assumptions

- DECIDED: Watney's lines are a report kind in the store, shown in place of the template ticker line.
- The expiry age after which a silent agent counts as gone is a setting with a default; its value is decided in planning. (The vision says reports expire; feature 5 uses the same rule.)
- The set of report kinds (for example started, progress, done, question, bug found, decision) and the exact fields are decided in planning from the use cases of features 5 to 11; this feature fixes the mechanism, the version rule and the constraints.
- The database technology and file location inside git's common directory are plan-level choices; the spec fixes only "one per repository, found through git's common directory".
- The database file itself is not committed to git (it is local state of one clone); whether it can be exported is out of scope. DECIDED: the database is local and git-ignored, shared by all worktrees of one clone. Each sol's snapshot is also written as a JSON file in the repo and committed (features 8 and 13); decisions and aliens stay in the database.
- Hooks that report automatically come later; the first version uses the explicit report tool.
- The `marstown` command is created here with only `report` and `query`; feature 3 and later add `act` and more. MCP tool generation is left to feature 3 and 7.
- Concurrency between agents is handled by the store (several writers at once); the mechanism is a plan-level choice.
- American spelling in all messages and the template documentation.
