# Data Model: Remaining Workplaces

## Report kinds (built by 002, template v2; [002 template-v2.md](../002-colony-store/contracts/template-v2.md) 4.8; copied here for reading only)

| Kind | Required detail | Optional detail | Meaning |
|---|---|---|---|
| `suggestion` | `id` (string, 1-64), `title` (string, 1-200) | none | Xavier suggests an improvement |
| `finding` | `id`, `title` | `needs_decision` (boolean, default false) | Scrooge found an inconsistency |
| `resolved` | `ref` (string, the `id` it ends) | none | A suggestion or finding was dealt with |

Common fields are those of template v1. `place_type` is optional and not needed for these kinds. The presence views skip `resolved` and count the other two like `progress`.

## Workplace type (built registry entries, `MarsTown.Colony.Registry.PlaceTypes`)

| Name | Label (scene) | Shape (scene) | Agent | Status |
|---|---|---|---|---|
| `audit-office` | AUDIT OFFICE | rectangle | Scrooge, fallback only | in the registry; drawn by T025; Scrooge is here only when his report names no feature or one with no building (FR-012) |
| `construction-site:<feature>` | the feature's building (004) | the building | Hodor builds, Scrooge audits | built (003, 005); Scrooge uses it from T050 |
| `review-office` | REVIEW OFFICE | hexagon | Xavier | in the registry; drawn by T025 |
| `farm` | Farm | farm layer (008) | Wright whenever he works | built; Wrights stand on its tiles, on the plots (T029) |
| `architecture-place` | ARCHITECTURE OFFICE, if kept | trapezoid, if kept | none now | in the registry; open decision D11, not drawn |

Labels and shapes are the scene's (the registry holds names only). Tiles come from the approved mockup (T021, T022).

## Open item (derived, nothing stored)

An item is a `suggestion` or `finding` event with no later `resolved` event from the same agent whose `detail.ref` equals its `detail.id`. Fields: `agent`, `id`, `title`, `needs_decision`, `raised_at`, `feature` (as reported, or null; added by T051). The place of a finding is the building of its `feature` when that feature has one, else `audit-office` (FR-013). A repeated `id` from one agent is the same item, with the first title.

State: open -> resolved (by a `resolved` event). Nothing returns to open.

## Scrooge's place (derived, nothing stored)

For a report of Scrooge: the building `construction-site:<feature id>` when the report's `feature` names a spec (folder name or number), else `audit-office`; a feature naming no spec adds the warning `place-feature-missing` and the presence note. See research R14.

## Wright tile at the farm (derived in the scene, nothing stored)

The presence rows of agents whose place is `farm`, ordered by `worktree_path` (ordinal; no path first). The farm tiles are ordered by ty ascending, then tx descending, from `(FarmTile.X + FarmSize - 1, FarmTile.Y)`. Row k takes tile number `k mod (FarmSize * FarmSize)` of that order, on the plots. No cap, no chip. See research R13.

## Colony JSON additions

See [contracts/workplace-data.md](contracts/workplace-data.md).

## Amendment A1 (2026-12-16): where a finding or suggestion is shown

- **Open item**: unchanged. `feature` stays and is used in the list text ("feature 004"), no longer to choose a place.
- **Place of a finding**: always `audit-office` (replaces "the building of its feature, else the audit office"). **Place of a suggestion**: `review-office` (it never had a place key).
- **Scrooge's place** (where he stands) is unchanged: the building of the feature his report names, else the audit office.
- **Beacon** (derived, nothing stored): `scrooge-finding` count = all open findings; `xavier-suggestion` count = all open suggestions; `place` per 006's contract.
