# Research: Carol and Trash

No `[NEEDS CLARIFICATION]` remains. Items marked PROPOSAL are choices the developer may overrule; each has a recommendation, and the plan follows the recommendation until told otherwise.

## R1 Where Carol's list, the approval and the sweep report live
- **Decision**: Existing report kinds of template v1 with a `detail.type` and the place type `trash-area`: Carol's list is a `decision` event by agent `Carol`; the developer's approval is a `decision` event with actor `commander`; Carol's sweep start is a `started` and her sweep report a `done` event. Shapes are in contracts/carol-events.md.
- **Rationale**: The spec decides "the list is an event in the store". Feature 2 says detail is free JSON for these kinds and that new kinds need a new template version, so no template change is needed.
- **Alternatives**: A new kind `carol_list` (template v2, wider change in feature 2); a list file in the repo (not shared the same way, and agents may not write it).
- **PROPOSAL P1** (recommend accept): Feature 6 owns "decision rows" with an acted-on flag. If feature 6 plans a different row shape, the approval event here is changed to match; the detail fields in contracts/carol-events.md are the only coupling.

## R2 What counts as one trash item
- **Decision**: One item per linked worktree other than the main checkout (kind `worktree`, name is its folder name, its branch is a field), plus one item per local branch other than `main` that is not checked out in any worktree (kind `branch`, name is the branch). A branch checked out in a worktree is not counted again. Worktrees under `.gemini/antigravity` and their branches are left out, as Carol's definition forbids touching them.
- **Rationale**: Spec Story 1 scenario 2 counts "two merged branches and one stale worktree" as 3. Counting the worktree and its branch separately would double count. Carol removes the worktree and then its branch together.
- **Alternatives**: Count both; count only branches.
- **PROPOSAL P2** (recommend accept): this item rule. It affects every count label, so the developer should see it once.

## R3 Reading git
- **Decision**: Read-only `git` processes, as in feature 2: `worktree list --porcelain`, `for-each-ref refs/heads`, `merge-base --is-ancestor`, `status --porcelain` per worktree, `log main..<branch> --format=%h %s`, and `rev-parse` for heads. An item is merged when its branch tip is an ancestor of `main`. A worktree with a detached head counts as unmerged unless its commit is an ancestor of `main`. Locked comes from `worktree list --porcelain` (`locked`). Prunable (folder missing) worktrees count as items and are clean.
- **Rationale**: Feature 2 already depends on real git; same results as Carol's own survey; nothing is written.
- **Alternatives**: A git library package (a download and a new dependency; rejected).

## R4 Stale list
- **Decision**: Carol's list stores a fingerprint: SHA-256 of the sorted lines `kind|name|head-sha` of all trash items at list time. The list is stale when it awaits approval and the fingerprint now differs. An approved list is not marked stale (Carol rechecks each item just before removing it, per her definition). Items in the list that no longer exist are ignored in counts and names.
- **Rationale**: Spec Story 2 scenario 7 and the edge cases; the fingerprint can be rebuilt from the repo.
- **PROPOSAL P3** (recommend accept): any repo change to the trash makes the list stale, even a harmless one, because a fresh list costs Carol little and the safe side is to ask again. The rest rule (R8) then applies to the fresh list.

## R5 Guard on the classification (FR-006)
- **Decision**: `ItemSafety` works out from git facts whether an item is clean to remove (merged, no uncommitted files, not locked, not used by a working agent). The class shown is Carol's, except that any item with an unsafe fact is shown as `keep` (locked, in use: reason) or `ask` (unmerged: the commits; dirty: the files) even if Carol's list says remove. An item missing from the list is "not yet listed", with a flag `will_not_sweep` and the reason when unsafe. In use means the latest report of a working agent has that worktree path.
- **Rationale**: FR-006 and SC-003 must hold even if Carol's list is wrong or old. The game still never deletes.
- **Alternatives**: Trust the list (SC-003 not guaranteed).

## R6 One-step sweep display (FR-009, SC-002)
- **Decision**: Carol writes a `started` sweep event (list id) when she begins and a `done` sweep event with `removed` and `failed` when finished. Between them the pile shows the list's remove items that are already gone from git as well as the real ones, so the label stays at the pre-sweep count. After `done` the section is derived from git alone: removed items are gone together, and failed ones remain with the failure in the ticker. If Carol never writes `started`, the trash simply follows git and the count may change item by item; that is the real state (FR-013).
- **Rationale**: Git cannot be removed atomically, so the one-step view comes from the two bracketing events.
- **PROPOSAL P4** (recommend accept): Carol's definition (`.claude/agents/carol.md`) must be changed to write these two events through `marstown report` and to write her list with the fingerprint. This is outside the game and outside this folder; Picard or the developer applies it. The plan's tests use a Carol double that behaves that way.

## R7 Who is working
- **Decision**: From the store view `agents-now`, an agent is working when its latest event is not `done` and is within the expiry (feature 2, A2). Picard, Carol and Watney are not counted. Agents with no live report are asleep. The waiting beacon names every working agent. If feature 5 later exposes a presence query, `WorkingAgents` calls it instead; nothing else changes.
- **Rationale**: Spec assumption "working means a live, unexpired report"; Picard's exclusion by name matches "Picard is always at the colony center".

## R8 The 48-hour rule (FR-015)
- **Decision**: When a list is made, if an earlier Carol list event exists less than 48 hours before it, Carol broke her rest rule by the developer's request and every remove item of the new list is named at approval as overriding the rule; otherwise none is named. The approval confirmation shows the names and the approval event records them in `overrides_rest_rule`. Without the developer's confirmation no approval event is written (so Carol does not sweep).
- **PROPOSAL P5** (needs the developer's reading): the spec says "each item whose last Carol run was less than 48 hours ago" and "Carol ran less than 48 hours ago". Since one run lists all items, this plan treats it per run: all remove items or none. A per-item reading (only items that were also in the earlier list) is a one-line change in `ListState`. Recommend the per-run reading.

## R9 Approval and permission
- **Decision**: `ApprovalService.Approve(actor, listId, confirmed48h)` checks the permission table of feature 3 (action `approve-carol-list`, commander only; the entry is added there when feature 3 is built, and until then the service holds a one-line check that the actor is `commander`). A refusal writes nothing from this feature (feature 3 records the refusal event, FR-012 there) and returns the Watney-declining text for the ticker. A stale list or a list that is not awaiting approval is refused with a reason. An approval writes one event and nothing else.
- **Rationale**: Spec FR-007, FR-008.

## R10 Drawing
- **Decision**: `TrashScene` turns the trash section into a list of draw primitives (testable without a window) that the MonoGame draw call executes: a pile of up to 12 stacked crates (hatched fill, one extra crate per item up to the cap), a count label, and a hexagon beacon with its label at the colony center. Selection lists items as text lines starting with `[remove]`, `[keep]`, `[ask]` or `[not yet listed]`, so the picture works without color (FR-014). Beacon states differ by label text and outline (solid, dashed for stale, double for approved).
- **Rationale**: Spec assumption "shapes drawn by code, no asset files"; feature 4 owns the drawing surface and golden images.
- **Alternatives**: Sprite assets (excluded by the spec).
- **PROPOSAL P6**: Per feature 4, UI work needs the developer's approved mockup before building. Recommend a detail mockup of the pile (empty, 3, 12+, mixed) and the beacon states before the drawing tasks start; tasks mark that as a gate.

## R12 Carol's workplace type
- **Decision**: Carol's definition file has no `Workplace:` line today (feature 5 fixes its format). The plan uses the place type `trash-area`.
- **PROPOSAL P7** (recommend accept): add `Workplace: trash-area` to `.claude/agents/carol.md` when feature 5 fixes the format. Outside this folder; Picard applies it.

## R11 Test approach
- **Decision**: A `CarolDouble` in tests plays Carol: it writes a list from real git facts, and on command removes the remove items with real `git worktree remove` and `git branch -d` in the fixture repo and writes `started` and `done`. It is test code only; the game code never does these. Time comes from `TestClock`.
- **Rationale**: Feature 2's harness is real git; reuse it (research R9 there).

## Reconciliation notes (2026-12-16)

- Carol's list and the approval are `decision` events; their `detail.type` (`carol_list`, `carol_approval`) is shape 3 of `decision` in [002 template-v2.md](../002-colony-store/contracts/template-v2.md) 4.10. No store change is needed. The approval's agent name is `Commander` (reserved name).
- Permission row `approve-carol-list` (kebab-case) is registered through 003's registrable permission table (template-v2.md section 9).
- Item definition refines 003 R5 (worktree and its branch are one item); see contracts/trash-colony-json.md.
- Carol's sweep removes worktrees and branches with git, approved by the developer separately; the game itself only reads (listed for the "nothing is deleted by the game" rule).
