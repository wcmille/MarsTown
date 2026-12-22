# Feature Specification: Carol and Trash

**Feature Directory**: `specs/010-carol-and-trash`

**Created**: 2026-12-16

**Status**: Planned (2026-12-16); in progress (2026-12-16): headless library, 003 and 006 hooks built (T001-T033, T039-T043); drawing waits for a detail mockup (T034); converged again 2026-12-21: T045 (Carol's ticker lines in the game) added, waits for T044

**Input**: Vision feature 10, "Carol and trash" (`docs/MarsTown_Vision.md`).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See the clutter on the map (Priority: P1)

The developer opens the colony and sees every worktree or branch that has not been cleaned up lying on the ground in the trash area as one pile. The pile grows with the number of items up to a cap, and a label gives the exact count; selecting the pile lists the items. The trash comes from the repository's worktree and branch list, so it is the same no matter which worktree the developer is looking from; the game keeps no list of its own.

**Why this priority**: Without visible trash there is nothing for Carol to sweep and nothing to approve.

**Independent Test**: Build a fixture repo, load it, and compare the colony JSON (and a golden image of the trash area) with the expected trash.

**Acceptance Scenarios**:

1. **Given** a fixture repo with only `main` and no extra worktrees, **When** the colony is derived, **Then** the trash area is empty and shows no pile and no count label.
2. **Given** a fixture repo with two merged branches and one stale worktree, **When** the colony is derived, **Then** one pile appears with the label "3 items", and selecting it lists the three names, each a branch or worktree name.
3. **Given** the trash from scenario 2, **When** the same repo is viewed from a different worktree of it, **Then** the same pile with the same count label and names appears.
4. **Given** a worktree that is unmerged or has uncommitted files, **When** the colony is derived, **Then** it is shown as an item Carol will not sweep (see Story 3), not as removable trash.
5. **Given** more items than the pile's cap, **When** the colony is derived, **Then** the pile is drawn no larger than at the cap and its label still gives the exact count of all items, not the cap.
6. **Given** trash exists but Carol has not yet made a list, **When** the colony is derived, **Then** the pile and exact count show, and the item names are listed with the classification "not yet listed"; nothing is called remove, keep or ask until Carol's list exists.

---

### User Story 2 - Approve one batch sweep (Priority: P1)

Carol's list is waiting on the developer. A beacon at the colony center shows that the list needs approval and how many items it holds. The developer reads the list, approves it, and Carol sweeps every approved item in one batch: the whole pile disappears at once, with no agent walking from item to item. A sweep event is stored.

**Why this priority**: This is the point of the feature: clean up in one approved step.

**Independent Test**: Fixture repo with trash, an event script (list produced, developer approves, Carol reports the sweep done), and the expected colony JSON before and after.

**Acceptance Scenarios**:

1. **Given** trash and a list from Carol awaiting approval, **When** the colony is derived, **Then** the colony center shows a beacon for Carol's list stating the number of items to remove.
2. **Given** that beacon, **When** the developer approves the list, **Then** a decision is recorded for Carol to act on, and the beacon changes to show the sweep is approved and waiting for Carol.
3. **Given** an approved list and no other agent working, **When** Carol reports the sweep done, **Then** a sweep event is stored, and in the next derived colony all swept items are gone together in one step (no intermediate state with some items gone, and the count label never shows a partial number).
4. **Given** the sweep is done, **When** the colony is derived again from the repo, **Then** the trash area is empty and the beacon is gone.
5. **Given** a list in which some remove item is younger than 48 hours (Carol ran less than 48 hours ago), **When** the developer is asked to approve, **Then** the confirmation names each such item and says that the developer's approval overrides Carol's 48-hour rest rule; without the approval, Carol does not sweep.
6. **Given** a list awaiting approval and no item younger than 48 hours, **When** the developer approves, **Then** the confirmation names no 48-hour item and approval proceeds.
7. **Given** a list made before the repo changed, **When** the colony is derived, **Then** the beacon shows the list as stale and the approve action is unavailable; a fresh list makes it available again.
8. **Given** an approved sweep that fails partway, **When** the colony is derived, **Then** the items actually gone are gone, the rest remain in the pile with the count label showing the number left, and the failure appears in the ticker.
9. **Given** the pile, the beacon and keep, ask and remove items, **When** the picture is checked without color, **Then** each is still told apart by shape, label or texture.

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
5. **Given** an approved list holding remove, keep and ask items, **When** the sweep runs, **Then** only the remove items disappear; the keep and ask items stay on the map, and the count label drops to the number left.

---

### User Story 4 - Carol waits while others work (Priority: P2)

Carol runs only when no other agent is working. Picard (always at the colony center) and agents asleep in their houses do not count as working. If another agent is at work when the developer approves, Carol does not start; the beacon says she is waiting and for whom. When the last other agent goes idle, Carol may start.

**Why this priority**: Sweeping while another agent works could remove something it is using.

**Independent Test**: Event script with Hodor reporting at a building, then approval; expect Carol waiting. Then Hodor goes home; expect Carol free to start.

**Acceptance Scenarios**:

1. **Given** Hodor is working at a feature building and the list is approved, **When** the colony is derived, **Then** the beacon says Carol is waiting for Hodor and no sweep event exists.
2. **Given** that waiting state, **When** Hodor's report expires and he returns home, **Then** the beacon says Carol may start.
3. **Given** no other agent is working, **When** the list is approved, **Then** Carol may start at once.
4. **Given** only Picard is at the colony center and every other agent is asleep, **When** the list is approved, **Then** Carol may start at once.

---

### User Story 5 - Only the developer approves (Priority: P1)

Approving Carol's list is a developer-only action. If an agent or Watney attempts it, it is refused and shown as Watney declining. The game never deletes, commits, merges or pushes by itself: it records the approval, and Carol acts on it.

**Why this priority**: Deleting worktrees and branches is the most destructive thing the colony does.

**Independent Test**: Event script with an approval from a non-developer actor; expect no decision recorded and a refusal message.

**Acceptance Scenarios**:

1. **Given** a list awaiting approval, **When** an agent or Watney attempts to approve, **Then** no decision is recorded, the beacon is unchanged and the ticker shows Watney declining.
2. **Given** an approval by the developer, **When** the colony is derived, **Then** the game itself has changed nothing in the repo; only Carol's later report changes what is shown.

---

### Edge Cases

- Carol's list is out of date because the repo changed after it was made: the beacon shows the list as stale and approval needs a fresh list; items that no longer exist are ignored (Story 2, sc.7).
- An item is removed from the repo by hand before the sweep: it simply disappears; the sweep event does not claim it.
- Carol's sweep fails partway: the items actually gone are shown gone, the rest remain as trash, and the failure appears in the ticker.
- The repo has no worktrees or branches other than `main`: empty trash area.
- Very many trash items: the pile stops growing at its cap and the label gives the exact count (Story 1, sc.5).
- Another agent starts working after approval but before Carol begins: Carol does not start (Story 4).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The colony MUST derive trash from the repository's worktree and branch list, shared by all worktrees of the repo, with nothing kept by the game itself.
- **FR-002**: The trash MUST be drawn as one pile that grows up to a cap, with a label giving the exact number of items. Selecting the pile MUST list each item's worktree or branch name and its classification (remove, keep or ask) from Carol's list; before Carol has made a list, each item MUST show as "not yet listed".
- **FR-003**: The trash area MUST be the workplace type named for Carol in `docs/Agent_Workplaces.md`, and MUST be empty when the repo has no clutter.
- **FR-004**: The colony center MUST show a beacon for Carol's list while it awaits approval, with the number of items to remove.
- **FR-005**: Carol's list MUST classify each item as remove, keep (with the reason) or ask (what would be lost), as Carol's definition describes.
- **FR-006**: Items that are unmerged, dirty, locked or in use MUST NOT be classified remove.
- **FR-007**: Approving the list MUST be a developer-only action, recorded as a decision for Carol to act on. Any other actor MUST be refused, and the refusal MUST be shown as Watney declining.
- **FR-008**: The game MUST NOT delete worktrees or branches, commit, merge or push; Carol performs the sweep and reports it.
- **FR-009**: Carol MUST sweep in one batch after approval: every approved remove item disappears in the same step, with no per-item walking, and a sweep event is stored.
- **FR-010**: Carol MUST NOT start while any other agent is working, as known from the colony store; Picard and sleeping agents MUST NOT count as working. The beacon MUST say she is waiting and for whom.
- **FR-011**: Only remove items MUST be swept; keep and ask items MUST remain on the map after a sweep.
- **FR-012**: A stale list (the repo changed since it was made) MUST be shown as stale and MUST NOT be approvable until refreshed.
- **FR-013**: A failed or partial sweep MUST leave the colony showing the real state of the repo.
- **FR-014**: Trash and beacons MUST NOT rely on color alone: shape, label or texture also differs.
- **FR-015**: Before the developer approves a sweep, the confirmation MUST name every item whose last Carol run was less than 48 hours ago; the developer's approval overrides Carol's 48-hour rest rule, and nothing else does.

### Key Entities

- **Trash item**: a worktree or branch not cleaned up; has a name, a kind (worktree or branch), a classification (remove, keep, ask) and a reason.
- **Carol's list**: the set of trash items with classifications, made at a moment in time, with a state (awaiting approval, approved, stale, swept).
- **Cleanup decision**: the developer's approval of a list, recorded for Carol to act on.
- **Sweep event**: a stored record that Carol removed the listed items, with the items actually removed.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For a fixture repo with N removable items, the developer sees one pile labeled with exactly N, and no pile for a clean repo; for N above the cap the pile is no larger than at the cap and the label still reads N.
- **SC-002**: After approval and a sweep, all N items disappear in one colony update (no state in which only some are gone).
- **SC-003**: In every scenario with unmerged, dirty, locked or in-use items, 0 of them are swept.
- **SC-004**: A non-developer approval attempt is refused 100% of the time and leaves the colony unchanged apart from the refusal message.
- **SC-005**: With another agent working, Carol never starts; the beacon names that agent.
- **SC-006**: The trash scenes match approved golden images for: empty, three items, a pile above the cap, and mixed remove/keep/ask.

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
- Carol's list is stored as an event in the colony store (decided below); it can be rebuilt from the repo.
- Carol's definition rule "if she ran less than 48 hours ago, say so and stop" is overridden by the developer's approval (decided below).
- Trash is a shape drawn by code in the MVP, with no asset files.
- The cap on the pile is 12 items.
- Carol's own animation (sweeping) is a placeholder from the feature 5 animation table.

### Open Questions

- DECIDED: one pile that grows to a cap, with an exact count label
- DECIDED: the developer's approval overrides the 48-hour rest rule; the confirmation names any item younger than 48 hours
- DECIDED: the list is stored as an event in the colony store; it is derived from the repo, so it can be rebuilt
