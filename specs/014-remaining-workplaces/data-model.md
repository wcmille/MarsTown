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
| `audit-office` | AUDIT OFFICE | rectangle | Scrooge | in the registry; drawn by T025 |
| `review-office` | REVIEW OFFICE | hexagon | Xavier | in the registry; drawn by T025 |
| `farm` | Farm | farm layer (008) | Wright whenever he works | built; Wrights stand on the apron (T029) |
| `architecture-place` | ARCHITECTURE OFFICE, if kept | trapezoid, if kept | none now | in the registry; open decision D11, not drawn |

Labels and shapes are the scene's (the registry holds names only). Tiles come from the approved mockup (T021, T022).

## Open item (derived, nothing stored)

An item is a `suggestion` or `finding` event with no later `resolved` event from the same agent whose `detail.ref` equals its `detail.id`. Fields: `agent`, `id`, `title`, `needs_decision`, `raised_at`. A repeated `id` from one agent is the same item, with the first title.

State: open -> resolved (by a `resolved` event). Nothing returns to open.

## Wright slot at the farm (derived in the scene, nothing stored)

The presence rows of agents whose place is `farm`, ordered by `worktree_path` (ordinal; no path first). Row k takes apron tile `(-2, FarmTile.Y + k)` for k = 0 to 3; rows 4 and up are counted in the overflow chip. See research R13.

## Colony JSON additions

See [contracts/workplace-data.md](contracts/workplace-data.md).