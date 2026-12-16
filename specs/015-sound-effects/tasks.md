---

description: "Task outline for Sound effects (feature 015), DRAFT, not for building until the developer sets the spec Planned"
---

# Tasks: Sound effects (outline only)

Outline in Red-Green order. Not final: it needs the plan and the developer's answers to D1 to D8. Each code task is preceded by its failing test and a "run, see red for the right reason" step.

## Phase 1: Decider (pure logic, headless)

- [ ] T001 Write failing tests for the sound decider: opening marks history seen and requests no sound; one new event requests one sound; the same event never sounds twice (US2, FR-004).
- [ ] T002 Implement the decider and the `IAudioPort` interface with a recording fake; green.
- [ ] T003 Write failing tests for the cap per frame, the merge per kind and the minimum gap per kind with an injected frame time (US1 sc.2, US2 sc.3, FR-005); implement.
- [ ] T004 Write failing tests for the event-kind table (enabled flags, one row per kind, FR-014); implement the table.

## Phase 2: Generated sounds

- [ ] T005 Write failing tests that each recipe yields PCM that is non-silent, within range, starts and ends at zero, within its length limit and distinct per kind (FR-006, FR-007, FR-012, FR-013); implement the sound bank.

## Phase 3: Settings and device

- [ ] T006 Write failing tests for mute, volume and their persistence (US3, FR-008); implement the settings.
- [ ] T007 Write a failing test that a throwing port leaves the loop running with one note (US4); implement the guard and the `SoundEffect` adapter (the only code that touches the device; no test uses it).
- [ ] T008 Write a failing test that the time-lapse never requests sounds (FR-011); implement.

## Phase 4: Window

- [ ] T009 Mockup of the sound control for the developer's approval (D5), then a failing test and the drawing in the style guide's look (FR-009).
- [ ] T010 Wire the decider into the game loop; manual run: hear each enabled sound once.
