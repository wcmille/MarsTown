# Data Model: Remaining Workplaces

## Report kinds added (defined in [002 template-v2.md](../002-colony-store/contracts/template-v2.md) 4.8; copied here for reading only)

| Kind | Required detail | Optional detail | Meaning |
|---|---|---|---|
| `suggestion` | `id` (string, 1-64), `title` (string, 1-200) | none | Xavier suggests an improvement |
| `finding` | `id`, `title` | `needs_decision` (boolean, default false) | Scrooge found an inconsistency |
| `resolved` | `ref` (string, the `id` it ends) | none | A suggestion or finding was dealt with |

Common fields are those of template v1. `place_type` is optional and not needed for these kinds.

## Workplace type (registry entry, feature 3's registry; fields `name`, `label`, `shape`, layout slot)

| Name | Label | Shape | Agent |
|---|---|---|---|
| `audit-office` | AUDIT OFFICE | rectangle | Scrooge |
| `review-office` | REVIEW OFFICE | hexagon | Xavier |
| `architecture-place` | ARCHITECTURE OFFICE | trapezoid | Wright (beyond the farm) |

Layout slot: tile rectangle in the workplace row (R2). The farm (`farm`) is feature 8's and is unchanged.

## Open item (derived, nothing stored)

An item is a `suggestion` or `finding` event with no later `resolved` event from the same agent whose `detail.ref` equals its `detail.id`. Fields: `agent`, `id`, `title`, `needs_decision`, `raised_at`.

State: open -> resolved (by a `resolved` event). Nothing returns to open.

## Colony JSON additions

See [contracts/workplace-data.md](contracts/workplace-data.md).
