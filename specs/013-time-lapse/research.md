# Research: Time-lapse

All items resolved or recorded as a proposal with a recommendation; none left as NEEDS CLARIFICATION. Proposals marked P are listed for the developer and Picard.

## R1 How a past sol is shown
- **Decision**: Read the stored snapshot's colony JSON and give it to feature 4's scene renderer, the same one the live map uses.
- **Rationale**: FR-001 forbids rebuilding from events; FR-004 and FR-005 require the same drawing as live (stages, heights, Planned mark, farm colors and textures all come from features 4, 8 and 12). Reusing the renderer means no second drawing path to keep in step.
- **Alternatives**: A time-lapse-only renderer (duplicates 004 and 012, drifts); replaying events (forbidden).

## R2 Playback without timers in tests
- **Decision**: `TimeLapseSession.Tick(TimeSpan elapsed)` advances an accumulator by the elapsed time; each `1/speed` seconds moves one sol. The UI calls `Tick` from the game loop with the frame time. Changing speed keeps the accumulator, so playback continues without restarting.
- **Rationale**: Deterministic tests (no sleeps, no real clock); matches US2 sc.4.
- **Alternatives**: `System.Threading.Timer` (flaky tests); `IClock` polling (needless).

## R3 Read-only enforcement
- **Decision**: Three layers. (1) The library does not reference the store or SQLite. (2) `FileSnapshotSource` opens files with `FileAccess.Read` and `FileShare.Read`. (3) Tests hash the database file, the repo working files and the snapshot folder before and after a replay (SC-003), and also replay with the snapshot files marked read-only.
- **Rationale**: FR-007 and SC-003. Layer 1 is the strongest: no write path exists.
- **Alternatives**: Convention only (not enforceable).

## R4 Action gate placement
- **Decision**: `TimeLapseGate.Check(actionName)` returns allowed when no session is open, otherwise a `ReadOnlyRefusal` (message "The time-lapse is read-only. Return to the present to do this."). The action dispatcher (feature 3's `act`, features 6 and 7's actions) asks the gate first and the permission table second. A refusal writes no event and is not shown as Watney declining.
- **Rationale**: FR-008 and US3 sc.2: the developer is allowed these actions live, so the permission table must not refuse them and the ticker must not show Watney declining. Refusing every action (not only the four named) keeps the replay from changing anything.
- **Alternatives**: Put a "time-lapse" row in the permission table (rejected by the spec: not a permission refusal); disable the buttons only (does not cover the headless `act` path).
- **Proposal P3**: Features 3 and 6 need one small addition: the dispatcher consults an optional `IActionGate` before the permission table. Recommendation: accept. The gate is owed to 003's dispatcher ([002 template-v2.md](../002-colony-store/contracts/template-v2.md) section 9 item 4). Scope note: `marstown act` run as a separate process cannot see the game's open session; the gate covers actions taken through the game window. Recommendation: accept for the MVP, since the time-lapse is a game-window view.

## R5 Gaps, damaged and newer-version snapshots
- **Decision**: The timeline spans lowest to highest sol found. A sol in the range with no file is `Missing`; a file that cannot be parsed, lacks its envelope, or whose content sol differs from its name is `Unreadable`; a file whose `snapshot_version` is above the supported version is `NewerVersion`. Each is shown by `UnavailableSolScene` (text naming the sol and the reason, plus a crossed-out frame, so it never relies on color). Playback does not skip them.
- **Rationale**: FR-010, spec edge case on gaps. A failed Start new day leaves no file and no sol number is used (feature 8 FR-008), so no gap appears (FR-011) without any special code.
- **Alternatives**: Skip bad sols (forbidden); renumber (forbidden).

## R6 Ticker narration
- **Decision**: Templates in `TimeLapseNarration`: "Time-lapse: showing sol {sol} of {last} ({date})."; "Time-lapse: sol {sol} is unavailable ({reason})."; "Time-lapse: nothing to replay yet." ; "Time-lapse: only one sol is stored; showing sol {sol}."; "Time-lapse: back in the present." Only the sol numbers, date and reason are filled in.
- **Rationale**: FR-012; no Claude session. The date is parsed to a date and reformatted, never copied as free text, so a hostile string in a snapshot cannot reach the ticker.

## R7 Data, not instructions
- **Decision**: Agent text inside a snapshot is passed to the scene as data only (feature 4 draws labels as text). Nothing from a snapshot is evaluated, used as a path or run.
- **Rationale**: spec edge case. A test puts hostile-looking text in a snapshot and checks it appears only as label text and the file system and session are unchanged.

## R8 Tests and golden images
- **Decision**: Fixture snapshot files are written by the test (`SnapshotFixture`) from small colony JSON values; the expected colony at each sol is a JSON file compared with `JsonAssert`. Golden PNGs are one per fixture sol, plus one for each unavailable reason, zero-snapshot and one-snapshot states. Golden images are approved by the developer before they are stored (feature 4's rule).
- **Rationale**: FR-013, SC-001, SC-002.

## Proposals for the developer (recommendation in each)

- **P1 Snapshot path and envelope (feature 8's plan owns it)**. This feature needs: files in one folder, sol number in the file name, JSON envelope `{ "snapshot_version": 1, "sol": n, "date": "yyyy-MM-dd", "colony": { ... } }`. Recommendation: feature 8's plan adopts exactly this (contracts/snapshot-input.md); if it differs, only `FileSnapshotSource` changes. Not a technology choice.
- **P2 Playback speeds**. Recommendation: 1, 2, 5, 10 sols per second, default 1. Constants; the spec leaves them open. Changing them changes only one file and its test.
- **P3 Action gate** (above). Needs a one-line addition to features 3 and 6's plans. Recommendation: accept.
- **P4 UI controls need an approved mockup before they are built** (Picard note 4, Hodor's rule). The panel (play, pause, step back, step forward, jump to sol, speed, return to present, and the unavailable placard) has no mockup yet. Recommendation: Picard has a mockup made and approved before the UI tasks (Phase 8) start; all earlier phases are headless and need none.
- **P5 Which copy of the snapshots to replay**. Recommendation: the main checkout's copy, as feature 8 FR-013 does for the sol counter, through feature 8's locator, so the time-lapse and the sol counter always agree. Not a technology choice.
- **P6 Opening position**. Recommendation: open at the first sol, paused, so the developer presses play (the spec says "plays from the first sol"). An alternative is auto-play on open; not chosen because the developer may want to jump first.

No new package, download or technology choice is needed.
