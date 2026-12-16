# Feature Specification: Time-lapse

**Feature Branch**: not applicable (specs are not tied to a branch)

**Created**: 2026-12-16

**Status**: Draft

**Input**: User description: "Time-lapse replays the colony through past sols from the stored daily snapshots."

**Feature number**: 13 (see the vision, `docs/MarsTown_Vision.md`)

## Dependencies

- Feature 3, Colony model: the shape of the colony JSON and the scenario harness.
- Feature 4, Map, UI shell and Watney's data core: map drawing, the messages ticker, and rendering scenes to PNG for golden-image checks.
- Feature 8, Farm and sols: the Start new day action, the sol counter and the dated daily snapshots that time-lapse replays.
- Feature 12, Building visuals: building stages, height equals task count (30-floor cap), the roof flag and the Planned mark, as they appear at each past sol.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Watch the colony grow (Priority: P1)

The developer starts a time-lapse and watches the colony from the first sol to the latest. Buildings rise as tasks complete, specs become Planned, houses appear, and the farm changes color and texture as coverage and complexity change. MarsTown can thus show how MarsTown built itself.

**Why this priority**: It is the whole point of the feature and delivers value alone.

**Independent Test**: Load a fixture repo with several stored snapshots, play from the first sol, and compare the colony shown at each sol with the expected colony JSON.

**Acceptance Scenarios**:

1. **Given** a fixture repo with snapshots for sols 1, 2 and 3, **When** the developer plays the time-lapse from sol 1, **Then** the colony shown is, in order, the snapshot of sol 1, then sol 2, then sol 3, and playback stops at sol 3.
2. **Given** a building with 2 of 5 tasks done at sol 2 and 5 of 5 done at sol 3, **When** the time-lapse moves from sol 2 to sol 3, **Then** the building's solid part grows from 2 to 5 tasks high and the wireframe above it disappears.
3. **Given** a spec that is Draft at sol 2 and Planned at sol 3, **When** the developer steps from sol 2 to sol 3, **Then** the Planned mark appears at sol 3 and not before.
4. **Given** a farm plot whose coverage falls between sols, **When** the time-lapse reaches the later sol, **Then** the plot shows the broken picture (weeds, cracked glass) and not by color alone.
5. **Given** the scene at each sol, **When** it is rendered to an image, **Then** it matches the approved golden image for that sol.

---

### User Story 2 - Step and jump to a sol (Priority: P2)

The developer pauses, steps one sol back or forward, or jumps to a chosen sol, for example the sol where a building stalled or a farm plot turned red.

**Why this priority**: Finding the moment something changed is the main debugging use.

**Independent Test**: With fixture snapshots, issue pause, step and jump commands and check the sol shown.

**Acceptance Scenarios**:

1. **Given** the time-lapse is paused at sol 3, **When** the developer steps back, **Then** sol 2 is shown and the sol counter display reads 2.
2. **Given** the time-lapse is at the first sol, **When** the developer steps back, **Then** nothing changes and no error appears.
3. **Given** snapshots for sols 1 to 10, **When** the developer jumps to sol 7, **Then** the colony of sol 7 is shown.
4. **Given** playback at a chosen speed, **When** the developer changes the speed, **Then** later sols advance at the new speed without restarting.

---

### User Story 3 - Return to the present safely (Priority: P2)

While replaying, the live colony is not changed and the developer can leave the time-lapse at any time to return to the present. The time-lapse never changes anything.

**Why this priority**: The replay must be trusted not to alter the real project data.

**Independent Test**: Snapshot the database, repo files and stored snapshots before and after a replay; they must be identical.

**Acceptance Scenarios**:

1. **Given** an agent reports while a time-lapse is playing, **When** the developer returns to the present, **Then** the live colony shows that report.
2. **Given** a time-lapse is playing, **When** the developer tries Mark Planned, Start new day, approve a merge or demolish a house, **Then** the action is refused with the time-lapse's own read-only message (not Watney declining, and not through the permission table), and nothing changes.
3. **Given** a completed replay, **When** the database, repo and stored snapshots are compared with their state before, **Then** they are identical.

---

### User Story 4 - Cope with few, missing or odd snapshots (Priority: P3)

The time-lapse shows a clear state when there is little to replay and keeps going when one snapshot is bad.

**Why this priority**: The first days of any project and any damaged file must not break the feature.

**Independent Test**: Fixture repos with zero, one, and several snapshots with one damaged file.

**Acceptance Scenarios**:

1. **Given** no snapshots, **When** the developer opens the time-lapse, **Then** a message says there is nothing to replay yet, and no error appears.
2. **Given** exactly one snapshot, **When** the developer opens the time-lapse, **Then** that sol is shown with a note that there is only one sol, and play has nothing further to advance to.
3. **Given** the snapshot for sol 4 is unreadable, **When** the time-lapse plays through sols 3 to 5, **Then** sol 4 is shown as unavailable (it is not skipped) and sols 3 and 5 still play.
4. **Given** a snapshot written by a newer version of MarsTown, **When** it is reached, **Then** it is shown as unavailable because it is from a newer version, and the others still play.
5. **Given** Start new day failed on a day because CodeMetrics failed, **When** the time-lapse plays, **Then** no snapshot exists for that attempt, the sols are consecutive, and no gap is shown.

---

### Edge Cases

- Sol numbers with a gap because a snapshot file was deleted: the missing sol is shown as unavailable, not renumbered and not skipped.
- Playing to the last sol: playback stops there and offers return to the present.
- A building with a very large task count at a past sol: drawn the same way as in the live view: 30 floors at most, with the true count in the label (feature 12).
- A house, agent or building that exists at an earlier sol and not now (or the reverse): shown only at the sols where the snapshot has it.
- The latest snapshot is older than the live colony: the live colony is the present; the time-lapse never invents a snapshot for it.
- A snapshot contains text from agents: shown as data, never as instructions.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST replay the colony by showing, in sol order, the JSON snapshot stored at each Start new day. It MUST NOT rebuild past states by replaying events.
- **FR-002**: The developer MUST be able to play, pause, step one sol back, step one sol forward, and jump to a chosen sol.
- **FR-003**: The developer MUST be able to choose the playback speed, and change it during playback.
- **FR-004**: Each sol shown MUST display the colony as stored: building stages and heights (height is task count), the Planned mark, houses, agents' places, the farm, and the sol number.
- **FR-005**: The farm MUST show past coverage and complexity with the same colors and the same shape or texture differences as the live farm.
- **FR-006**: The system MUST NOT change the live colony while a time-lapse runs, and the developer MUST be able to return to the present at any time.
- **FR-007**: The time-lapse MUST be read-only: it MUST NOT write to the database, the repo or any stored snapshot.
- **FR-008**: While a time-lapse is active, developer-only actions (Mark Planned, Start new day, approve a merge, demolish a house) MUST be refused. The time-lapse is read-only, so the refusal is its own message saying so; it is not a permission-table refusal and is not shown as Watney declining, because the developer is allowed these actions in the live colony.
- **FR-009**: With zero snapshots the system MUST show a clear nothing-to-replay state; with one snapshot it MUST show that sol and say there is only one.
- **FR-010**: A missing, unreadable or newer-version snapshot MUST be shown as unavailable for that sol only (never skipped), and all other sols MUST still play.
- **FR-011**: Sols for which Start new day failed MUST leave no snapshot, and the time-lapse MUST show no gap for them.
- **FR-012**: The messages ticker MUST show templated narration that states which sol is being shown, filled in from the snapshot data.
- **FR-013**: Every scene MUST be checkable two ways: the colony at a sol as JSON from a fixture repo with stored snapshots (scenario harness), and the scene rendered to an image compared with an approved golden image.
- **FR-014**: The time-lapse MUST work on any project folder that has a `specs/` directory and stored snapshots.
- **FR-015**: Snapshot retention: the system MUST keep every snapshot Start new day stores. DECIDED: every snapshot is kept; pruning would be a developer-only action in a later feature.
- **FR-016**: Heights of buildings with very large task counts MUST follow the same height function as feature 12. DECIDED: 30-floor cap, true count in the label.

### Key Entities

- **Snapshot**: A dated JSON record of the derived colony stored at a Start new day, with its sol number and a format version.
- **Sol**: A game day; the counter advances only when Start new day succeeds.
- **Time-lapse session**: The current replay state: the sol shown, play or pause, the speed, and the way back to the present. It holds no colony data of its own.
- **Colony at a sol**: The colony as read from one snapshot, drawn like the live colony.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For a fixture repo with N snapshots, playing from the first to the last sol shows exactly N colonies in order, and each equals its expected colony JSON.
- **SC-002**: The rendered scene at every sol of the fixture matches its approved golden image.
- **SC-003**: After any replay, a comparison of the database, repo files and stored snapshots shows zero differences.
- **SC-004**: With zero, one, and one-damaged-of-several snapshots, the developer sees a clear message or the other sols play, in 100 percent of fixture cases, with no error dialog.
- **SC-005**: Every developer-only action attempted during a replay is refused in 100 percent of fixture cases.
- **SC-006**: The developer can find and show a chosen sol in at most 2 actions (jump and confirm by the displayed sol number).

## Assumptions

- The snapshot stored at each Start new day (feature 8) holds the whole derived colony and a format version, so a sol can be shown without other sols. Whether it is later changed to a delta is not decided here.
- Playback speeds, the exact control layout and keyboard shortcuts are not decided here; the spec requires only the abilities in FR-002 and FR-003, and the look follows the style guide.
- A newer-version or unreadable snapshot is shown as unavailable and never skipped; there is no setting for this.
- A sol with no snapshot because the day was not advanced does not exist; no placeholder is made.
- The UI technology is chosen in feature 4 and its plan; nothing here depends on it.
- Graphics are the MVP shapes drawn by code; golden images are made from them.
- The developer is the only user; no multi-user or sharing view is planned.
