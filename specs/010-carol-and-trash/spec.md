# Feature Specification: Carol and Trash

**Feature Directory**: `specs/010-carol-and-trash`

**Created**: 2026-12-16

**Status**: Draft

**Input**: Vision feature 10, "Carol and trash" (`docs/MarsTown_Vision.md`).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See the clutter on the map (Priority: P1)

The developer opens the colony and sees every worktree or branch that has not been cleaned up lying on the ground in the trash area. The pile shows how much clutter there is and which items it is made of. The trash comes from the repository's worktree and branch list, so it is the same no matter which worktree the developer is looking from; the game keeps no list of its own.

**Why this priority**: Without visible trash there is nothing for Carol to sweep and nothing to approve.

**Independent Test**: Build a fixture repo, load it, and compare the colony JSON (and a golden image of the trash area) with the expected trash.

**Acceptance Scenarios**:

1. **Given** a fixture repo with only `main` and no extra worktrees, **When** the colony is derived, **Then** the trash area is empty and shows no trash objects.
2. **Given** a fixture repo with two merged branches and one stale worktree, **When** the colony is derived, **Then** exactly three trash objects appear, each labeled with its branch or worktree name.
3. **Given** the trash from scenario 2, **When** the same repo is viewed from a different worktree of it, **Then** the same three trash objects appear.
4. **Given** a worktree that is unmerged or has uncommitted files, **When** the colony is derived, **Then** it is shown as an item Carol will not sweep (see Story 3), not as removable trash.

---

### User Story 2 - Approve one batch sweep (Priority: P1)

Carol's list is waiting on the developer. A beacon at the colony center shows that the list needs approval and how many items it holds. The developer reads the list, approves it, and Carol sweeps every approved item in one batch: all the trash disappears at once, with no agent walking from item to item. A sweep event is stored.

**Why this priority**: This is the point of the feature: clean up in one approved step.

**Independent Test**: Fixture repo with trash, an event script (list produced, developer approves, Carol reports the sweep done), and the expected colony JSON before and after.

**Acceptance Scenarios**:

1. **Given** trash and a list from Carol awaiting approval, **When** the colony is derived, **Then** the colony center shows a beacon for Carol's list stating the number of items to remove.
2. **Given** that beacon, **When** the developer approves the list, **Then** a decision is recorded for Carol to act on, and the beacon changes to show the sweep is approved and waiting for Carol.
3. **Given** an approved list and no other agent working, **When** Carol reports the sweep done, **Then** a sweep event is stored, and in the next derived colony all swept items are gone together in one step (no intermediate state with some items gone).
4. **Given** the sweep is done, **When** the colony is derived again from the repo, **Then** the trash area is empty and the beacon is gone.

---

### User Story 3 - Nothing risky is swept (Priority: P1)

Carol's list sorts every item as remove, keep (with the reason) or ask (what would be lost). Only items marked remove are swept. An item that is dirty, unmerged, locked or in use is never silently swept: it shows as keep or ask, with its reason visible to the developer.

**Why this priority**: A sweep that can lose work is worse than clutter.

**Independent Test**: Fixture repo with one merged clean branch, one unmerged worktree and one dirty worktree; approve; check that only the merged one goes.

**Acceptance Scenarios**:

1. **Given** a merged, clean, unused worktree, **When** Carol lists it, **Then** it is marked remove.
2. **Given** an unmerged worktree, **When** Carol lists it, **Then** it is marked ask, naming the commits that would be lost.
3. **Given** a worktree with uncommitted files, **When** Carol lists it, **Then** it is marked ask, naming the files that would be lost.
4. **Given** a locked worktree or one in use by an agent, **When** Carol lists it, **Then** it is marked keep, with the reason.
5. **Given** an approved list holding remove, keep and ask items, **When** the sweep runs, **Then** only the remove items disappear; the keep and ask items stay on the map.

---

### User Story 4 - Carol waits while others work (Priority: P2)

Carol runs only when no other agent is working. If another agent is at work when the developer approves, Carol does not start; the beacon says she is waiting and for whom. When the last other agent goes idle, Carol may start.

**Why this priority**: Sweeping while another agent works could remove something it is using.

**Independent Test**: Event script with Hodor reporting at a building, then approval; expect Carol waiting. Then Hodor goes home; expect Carol free to start.

**Acceptance Scenarios**:

1. **Given** Hodor is working at a feature building and the list is approved, **When** the colony is derived, **Then** the beacon says Carol is waiting for Hodor and no sweep event exists.
2. **Given** that waiting state, **When** Hodor's report expires and he returns home, **Then** the beacon says Carol may start.
3. **Given** no other agent is working, **When** the list is approved, **Then** Carol may start at once.

---

### User Story 5 - Only the developer approves (Priority: P1)

Approving Carol's list is a developer-only action. If an agent or Watney attempts it, it is refused and shown as Watney declining. The game never deletes, commits, merges or pushes by itself: it records the approval, and Carol acts on it.

**Why this priority**: Deleting worktrees and branches is the most destructive thing the colony does.

**Independent Test**: Event script with an approval from a non-developer actor; expect no decision recorded and a refusal message.

**Acceptance Scenarios**:

1. **Given** a list awaiting approval, **When** an agent actor attempts to approve, **Then** no decision is recorded, the beacon is unchanged and the ticker shows Watney declining.
2. **Given** the same list, **When** Watney attempts to approve, **Then** the same refusal applies.
3. **Given** an approval by the developer, **When** the colony is derived, **Then** the game itself has changed nothing in the repo; only Carol's later report changes what is shown.

---

### Edge Cases

- Carol's list is out of date because the repo changed after it was made: the beacon shows the list as stale and approval needs a fresh list; items that no longer exist are ignored.
- An item is removed from the repo by hand before the sweep: it simply disappears; the sweep event does not claim it.
- Carol's sweep fails partway: the items actually gone are shown gone, the rest remain as trash, and the failure appears in the ticker.
- The repo has no worktrees or branches other than `main`: empty trash area.
- Very many trash items: the trash stays readable (see the open question on scaling).
- Another agent starts working after approval but before Carol begins: Carol does not start (Story 4).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The colony MUST derive trash from the repository's worktree and branch list, shared by all worktrees of the repo, with nothing kept by the game itself.
- **FR-002**: Each trash object MUST show the name of the worktree or branch it stands for and its classification (remove, keep or ask).
- **FR-003**: The trash area MUST be the workplace type named in Carol's definition file, and MUST be empty when the repo has no clutter.
- **FR-004**: The colony center MUST show a beacon for Carol's list while it awaits approval, with the number of items to remove.
- **FR-005**: Carol's list MUST classify each item as remove, keep (with the reason) or ask (what would be lost), as Carol's definition describes.
- **FR-006**: Items that are unmerged, dirty, locked or in use MUST NOT be classified remove.
- **FR-007**: Approving the list MUST be a developer-only action, recorded as a decision for Carol to act on. Any other actor MUST be refused, and the refusal MUST be shown as Watney declining.
- **FR-008**: The game MUST NOT delete worktrees or branches, commit, merge or push; Carol performs the sweep and reports it.
- **FR-009**: Carol MUST sweep in one batch after approval: every approved remove item disappears in the same step, with no per-item walking, and a sweep event is stored.
- **FR-010**: Carol MUST NOT start while any other agent is working, as known from the colony store; the beacon MUST say she is waiting and for whom.
- **FR-011**: Only remove items MUST be swept; keep and ask items MUST remain on the map after a sweep.
- **FR-012**: A stale list (the repo changed since it was made) MUST be shown as stale and MUST NOT be approvable until refreshed.
- **FR-013**: A failed or partial sweep MUST leave the colony showing the real state of the repo.
- **FR-014**: Trash and beacons MUST NOT rely on color alone: shape, label or texture also differs.

### Key Entities

- **Trash item**: a worktree or branch not cleaned up; has a name, a kind (worktree or branch), a classification (remove, keep, ask) and a reason.
- **Carol's list**: the set of trash items with classifications, made at a moment in time, with a state (awaiting approval, approved, stale, swept).
- **Cleanup decision**: the developer's approval of a list, recorded for Carol to act on.
- **Sweep event**: a stored record that Carol removed the listed items, with the items actually removed.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For a fixture repo with N removable items, the developer sees exactly N trash objects, and none for a clean repo.
- **SC-002**: After approval and a sweep, all N items disappear in one colony update (no state in which only some are gone).
- **SC-003**: In every scenario with unmerged, dirty, locked or in-use items, 0 of them are swept.
- **SC-004**: A non-developer approval attempt is refused 100% of the time and leaves the colony unchanged apart from the refusal message.
- **SC-005**: With another agent working, Carol never starts; the beacon names that agent.
- **SC-006**: The developer can find Carol's list and approve it from the colony center in under 30 seconds.
- **SC-007**: The trash scenes match approved golden images for: empty, three items, and mixed remove/keep/ask.

## Dependencies

- Feature 2, Colony store: events, decisions, "is anyone working?" query.
- Feature 3, Colony model: derived trash, place registry, actors and permissions, scenario harness.
- Feature 4, Map, UI shell and Watney's data core: the map, labels, beacons' drawing surface, ticker.
- Feature 5, Agent presence: who is working and where; Carol's own presence at the trash area.
- Feature 6, Colony center desk: beacons and recorded decisions.

## Assumptions

- Carol keeps her current job: she surveys, lists and removes only what the developer approves; the game adds the beacon, the decision and the picture.
- "Working" means an agent with a live, unexpired presence report (feature 5).
- The trash area is a place type in the registry (feature 3); its position on the map follows the style guide.
- Where Carol's list is stored is not decided: it is stored in the colony store or in a file in the repo, but never in private game state (see clarification below).
- Whether Carol's definition rule "if she ran less than 48 hours ago, say so and stop" applies to a sweep the developer has approved is not decided (see below).
- Technology for the UI is not decided; trash is a shape drawn by code in the MVP, with no asset files.
- Carol's own animation (sweeping) is a placeholder from the feature 5 animation table.

### Open Questions

- [NEEDS CLARIFICATION: How is trash drawn and scaled when there are very many items (for example 40 worktrees): individual objects, stacks with a count, or a pile whose size grows to a cap?]
- [NEEDS CLARIFICATION: Does Carol's 48-hour rest rule apply to a sweep the developer has just approved, or does approval override it?]
- [NEEDS CLARIFICATION: Where is Carol's list stored: in the colony store as an event, or as a file in the repo that other agents can read?]
