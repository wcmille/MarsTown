# Specification Quality Checklist: Center Menu

**Created**: 2026-12-16
**Feature**: [spec.md](../spec.md)

## Content Quality

- [x] No implementation detail beyond the projects this extends (the spec names `MarsTown.Scene`, the store and `Program` because the work is an extension of them)
- [x] Focused on user value
- [x] All mandatory sections completed

## Requirement Completeness

- [x] The developer's nine answers are each covered by a requirement (research R1)
- [x] Requirements are testable and unambiguous
- [x] Success criteria are measurable
- [x] Acceptance scenarios, edge cases, dependencies and assumptions defined
- [x] Relation to 002, 003, 004 and 006 stated; nothing edited in place
- [ ] Draft decisions answered by the developer: D3 (new files only), D15 and D16 are DECIDED 2026-12-16 and D4 is superseded; D1, D2, D5 to D14, D17 and D18 remain Draft (slice 2 and the hook channel)

## Notes

- The status stays Draft until the developer decides.
- No mockup (developer: "Accept, no mockup"); the dialog candidates are shown under the optimistic image policy.
- Open point for the build: how the map's hit test treats screen-anchored parts (research R3); the plan avoids depending on it.
