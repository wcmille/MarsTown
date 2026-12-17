# Data Model: Colony Model

The model has no tables. These are the derived records and the inputs they come from. JSON shape: [contracts/colony-json.md](contracts/colony-json.md).

## Colony

| Field | Notes |
|---|---|
| `model_version` | integer, 1 |
| `features` | list of Feature |
| `agents` | list of Agent |
| `places` | list of Place |
| `objects` | list of MapObject |
| `trash` | list of TrashItem |
| `messages` | Watney's messages, latest 50, oldest first |
| `review_flags` | list of ReviewFlag |
| `warnings` | list of Warning |

## Feature (building)

| Field | Rule |
|---|---|
| `id` | spec directory name, for example `002-colony-store` |
| `number` | integer from the directory prefix, or null |
| `name` | title after `# Feature Specification:`; else the directory name without its prefix |
| `status` | `Draft` or `Planned` (research R2: Planned, In progress, Built, Implemented and Done all give Planned; amended 2026-12-16); `status_text` is the raw value |
| `status_synced` | true, false (out of step with the store), or null (no store) |
| `stage` | `blueprint`, `hologram`, `annotated-hologram`, `solid` (R3) |
| `tasks_done`, `tasks_remaining` | counts from task lines |
| `placeholder_height` | true when there are no task lines |
| `progress` | done / total, 0 when total is 0 |
| `tasks_tentative_done` | T055: `detail.tasks_done` of the latest live `progress` report for the feature (a whole number of 0 or more; other values ignored), capped at the total, only when greater than `tasks_done`; else null (also with no store or no task lines). Tentative: the merged `tasks.md` stays definitive |

## Agent

| Field | Rule |
|---|---|
| `name` | from definition file, or from reports when unknown |
| `known` | false when reports exist but no definition file |
| `house` | `house:<name>` or null when unknown |
| `workplace_types` | list of type names from the `Workplace:` line |
| `place` | place id; the house when idle, expired or unplaceable |
| `last_report` | latest event: `kind`, `feature`, `place_type`, `recorded_at`, `live`; null when none |

## Place

`id` and `type`. Types (registry): `construction-site`, `colony-center`, `farm`, `alien-attack-site`, `research-facility`, `trash-area`, `house`, `data-core`, `architecture-place`. Singletons use the type as id; others add `:<feature or agent>`.

## MapObject

`id`, `kind`, `place`, `label`. Kinds (registry): `building`, `house`, `agent`, `alien`, `trash-item`, `greenhouse`, `beacon`, `colony-center`, `data-core`. This feature derives `building`, `house`, `agent`, `trash-item`, `colony-center` and `data-core`; `alien`, `greenhouse` and `beacon` are named for later features and not derived.

## TrashItem

`kind` (`worktree` or `branch`), `name`, `reason` (`path-missing`, `merged`).

## Warning and ReviewFlag

Warning: `code`, `subject`, `message`. Codes: `status-missing`, `status-unrecognized`, `spec-number-missing`, `spec-number-duplicate`, `spec-file-missing`, `status-out-of-step`, `agent-name-missing`, `agent-workplace-missing`, `workplace-unknown-type`, `place-type-not-listed`, `place-feature-missing`, `agent-unknown`, `not-a-git-repository`, `store-missing`, `store-unreadable`, `default-branch-missing`.

ReviewFlag: `feature`, `from`, `to`, `changed_by`.

## Actor, action, permission

Actors: `commander`, `watney`, `agent`. Actions and who may do each (the one table):

| Action | commander | watney | agent |
|---|---|---|---|
| `mark-planned` | yes | no | no |
| `start-new-day` | yes | no | no |
| `approve-merge` | yes | no | no |
| `demolish-house` | yes | no | no |
| `say` (Watney's message) | no | yes | no |
| `sync-status` | yes | yes | yes |

`start-new-day`, `approve-merge` and `demolish-house` are only permission-checked here; when allowed they answer `unavailable` (their work is feature 6, 8 and 11). No action offers commit, merge or push (FR-016).

## Input readers

- **SpecFolder**: id, spec text, plan present, tasks text.
- **AgentFile**: path, name, workplace line.
- **GitState**: is repository, worktrees (path, branch, prunable), local branches with tips, default branch, merged set.
- **StoreSnapshot**: latest event per agent, spec statuses, Watney messages, live worktree set, expiry.

## State transitions

Spec status: Draft to Planned only by the commander through the game (file edit plus event), or by an outside edit replicated by the sync and flagged. Planned back to Draft is not offered.

## Template v2 additions

- `Place.locked`: boolean, true only for the `research-facility` whose latest subject state is `destroyed`.
- Place registry adds `audit-office` and `review-office` (eleven types).
- `Agent.house`: null while the house's latest subject state is `destroyed`.
- Reserved names (`Commander`, `Watney`, `StatusSync`, `MarsTown`) are never agents.
- Warning code added: `contributor-failed`.
- `PermissionTable` is registrable; extra actions come from other features (research R15).
