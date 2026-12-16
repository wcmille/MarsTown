# Research: Remaining Workplaces

No NEEDS CLARIFICATION remain. Proposals for the developer are marked P.

## R1 Place type names and buildings (D1)
- **Decision**: `audit-office` (Scrooge), `review-office` (Xavier), `architecture-place` (Wright). Three separate buildings, as the spec's assumption says. Names are stable registry keys used in `Workplace:` lines and in reports' `place_type`.
- **Rationale**: One type per job keeps `Workplace:` lines readable; the farm keeps Wright's code quality work (FR-007).
- **Alternatives**: Scrooge and Xavier sharing one building (the spec leaves this to the developer; it would need two agents at one place, which 005 already handles). Keep separate.

## R2 Map position (D2)
- **Decision**: A "workplace row" south of the colony center in 4's layout; order west to east: audit office, review office, then farm and architecture office side by side. Exact tile coordinates are written in `WorkplaceTypes.cs` after 4's layout contract exists (T001).
- **Rationale**: Keeps Wright's two places adjacent; the spec leaves the position to the plan.
- **Alternatives**: Scatter around the map (no gain).

## R3 Where suggestions and findings live (D3) - P1, PROPOSAL
- **Settled (2026-12-16)**: the three kinds are in the consolidated v2, [002 contracts/template-v2.md](../002-colony-store/contracts/template-v2.md) 4.8, built by 002's block "Template v2 (after T036)"; this feature builds no store code. The original proposal text follows. Proposal P1: add three report kinds to the colony store as template v2: `suggestion` and `finding` (detail: `id` string required, `title` string required, finding also `needs_decision` boolean, default false) and `resolved` (detail: `ref` string required, the `id` it ends). Unknown top-level fields stay rejected. Feature 9's alien fields go into the same v2 (whichever feature is built first creates v2; the other adds to it, with a version note in the doc).
- **Recommendation**: accept. The spec says the game keeps no private state and findings go in the shared database or files; the store already gives validation, history and the direct-insert path, and the kinds are what beacons need.
- **Alternatives**: (a) Markdown files in the repo (`docs/Agent_Notes_Xavier.md` and the like): no schema, parsing is brittle, and "dealt with" has no marker. (b) Reuse `decision` or `question`: mixes meanings with feature 6's own decisions and questions and would show wrong beacons. (c) A separate table: bypasses 002's rules.
- **Impact**: none here; 002's appended block carries it.

## R4 Lifecycle of "dealt with" (D4) - P2, PROPOSAL
- **Proposal P2**: an item is open from its `suggestion`/`finding` event until a later `resolved` event with `detail.ref` equal to its `id` (same agent). The `resolved` event can come from any actor (the store enforces no permissions, 002 A5); the usual senders are the developer through 6's actions or the raising agent. On resolve: the beacon item disappears and the item leaves Scrooge's place list in the same derivation. A `resolved` that names no open item is ignored (data, no error). A repeated `id` from one agent is the same item (the first event's title stays).
- **Recommendation**: accept: simplest, append-only, and testable.
- **Alternatives**: keep resolved findings on the place as struck-through entries (needs an aging rule; more scope). Resolve only by commander (would need 3's permission table entry; proposal only if the developer wants it).

## R5 What a finding looks like at Scrooge's place
- **Decision**: the place lists open findings (count and titles in colony JSON, the drawing shows a count tag "N findings" and a mark per finding with text, not color alone). Findings that need a decision carry `needs_decision: true`, drawn with a "!" mark and the word "decision".

## R6 Beacons
- **Decision**: register two beacon kinds with 6's registry: `xavier-suggestion` (items = open suggestions; label "Xavier: N") and `scrooge-finding` (items = open findings with `needs_decision`; each labeled "Scrooge: <title>"). Labels are text so the count is told by label and not color (SC-004). Titles are truncated for drawing only; JSON keeps the full text.

## R7 Presence rules, mismatch and unknown types (D6)
- **Decision**: no code here. Feature 5 stands the agent at the reported type if listed in its `Workplace:` line and present in the registry; otherwise at house with warning `workplace_not_listed` (type not in the line) or `unknown_workplace_type` (type not in registry). Tests in this feature prove the new types resolve and pin the fallbacks with this feature's fixtures. If 5's plan chooses other warning codes, the fixtures follow 5.

## R8 Two agents at one place (D5)
- **Decision**: no rule here. 5's decided same-building overlap rule applies.

## R9 Drawing and golden image
- **Decision**: labeled shapes by code (FR-008) through 4's drawing layer on MonoGame 3.8.6.1: audit office a rectangle, review office a hexagon, architecture office a trapezoid, each with its text label; distinct outlines mean no reliance on color. The golden image of the scene with all three agents at work is produced by 4's golden tool and must be approved by the developer before it is committed as golden (Hodor's UI rule); the task makes that a gate.
- **Alternatives**: sprites (style guide, later).

## R10 Report text is data
- **Decision**: titles and messages are rendered as text only, never parsed, evaluated or used as paths.
