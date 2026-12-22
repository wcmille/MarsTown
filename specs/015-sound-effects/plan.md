# Implementation Plan: Sound effects (015)

**Spec**: [spec.md](spec.md) | **Date**: 2026-12-21 | **Status of the spec**: Planned (the developer, 2026-12-21, D1 to D8 as recommended)

## Summary

Short generated sounds for new colony events. A pure decider turns the events and colony facts of each read into at most three sound kinds; a sound bank makes their PCM in code; a player sends them to an audio port with the volume, unless muted; a small settings file keeps mute and volume. The window holds one `GameSound` object that does the wiring, and a speaker control at the right end of the ticker strip shows and changes the state.

## Technical context

- C# on .NET (the solution's target), Windows only (constitution II). xUnit tests, fast and headless.
- Audio: MonoGame DesktopGL `SoundEffect(byte[] buffer, int sampleRate, AudioChannels.Mono)` (D2), already referenced by `MarsTown.Game` with OpenAL. No new package, no download, no file.
- New projects: `src/MarsTown.Sound` (pure: table, events, facts, decider, bank, player, settings; references `MarsTown.Scene` for `ColonyView` only) and `tests/MarsTown.Sound.Tests`. The device adapter and the window wiring are in `MarsTown.Game`; the control's drawing is in `MarsTown.Scene`.

## Constitution check

- I: sounds show the work of building software (events of the colony). Pass.
- II: Windows desktop, C#, MonoGame. Pass.
- III: every task below starts with a failing test; device code (`MonoGameAudio`) is a thin adapter with no logic, the only untested code, like the renderer's device calls.
- IV: the style guide gains `docs/style-guide/sound.md` (Markdown first) and its HTML mirror is regenerated.

## Design

### Data table (FR-014, D1)

`SoundTable.Default`: 13 rows `(SoundKind Kind, string Character, SoundRecipe Recipe, bool Enabled)` in the spec's order; rows 1 to 9 enabled, 10 to 13 disabled. The row order is also the priority when more than three kinds are new in one frame.

### Event kinds (FR-001, FR-002, Assumptions)

Two sources, both read only:

| Kind | Source |
|---|---|
| AgentStarts | history row `started` |
| TaskComplete | facts: a feature's done count (the larger of merged and tentative) went up |
| FeatureDone | facts: a feature's status became `Done` |
| AlienFound | history row `bug_found` |
| AlienDies | facts: an alien that was not dead is now `dead` |
| DecisionRequest | history row `decision_request` |
| TestRed, TestGreen | history row `test_result` with a `red` (a `green`) result |
| SolRollover | history row `progress` with `detail.event` `new_day_ok` (008's Start new day) |
| MarkPlanned (off) | history row `spec_status` with `detail.status` `Planned` |
| WatneyDeclines (off) | history row `decision` with `detail.refused` true |
| HouseChanges (off) | facts: a feature appeared or left |
| TrashPiles (off) | no source yet; the row is kept for the developer to enable when 010's trash events reach the game |

`SoundEvents.Read(json)` keeps only the event id and the kind; it never reads `message` or any other text, and `SoundEvent(long Id, SoundKind Kind)` has no text field ("agent-written text never reaches the sound code").

### Decider (FR-003 to FR-005, FR-011, D3)

`SoundDecider.Decide(SoundFrame frame, TimeSpan now)`, where `SoundFrame(Events, Facts, Replay)`:

- The first frame after construction or `Reset()` (a project opened or switched) marks every event and the facts seen and returns nothing.
- New events have an id above the highest seen. A store refresh that returns the same ids, or an unreadable store that returns none, adds nothing.
- Fact kinds compare this frame's facts with the last frame's; when either is missing (no colony, a refusal, a stale or missing state) nothing sounds and the new facts become the base.
- A replay frame (013's time-lapse, when built) marks its events seen, drops the fact base and returns nothing.
- Enabled kinds only; one per kind per frame; kinds within 250 ms of their last sound are dropped; at most 3, in table order; the rest are dropped, never queued.

### Sound bank (FR-006, FR-007, FR-012, FR-013, D8)

A recipe is a list of tone segments (wave sine, square, saw or noise; start and end frequency; seconds; optional wobble; optional second frequency for a chord; decay). `SoundBank.Generate` renders mono 16-bit samples at 22050 Hz with a short attack and release, so the first and last samples are 0, the peak stays under 60 percent of full scale (no clipping), each sound is at most 0.5 s (the sol rollover at most 1.5 s). Noise uses a fixed seed, so the bank is deterministic. Green rises, red falls.

### Port, player, settings (US3, US4, FR-008, FR-010, D4, D6, D7)

- `IAudioPort.Play(SoundKind kind, float volume)`. Tests use a recording fake and a throwing fake.
- `SoundPlayer(Func<IAudioPort> open)`: creates the port on the first sound it must play (so a muted game never touches the device), plays each kind at the volume, and on any exception from opening or playing stops for good and returns one note: "Sound is unavailable." Muted or volume 0 plays nothing.
- `SoundSettings(bool Muted, int VolumePercent)`: default muted, 50 percent; `Toggle()`, `Step(steps)` in steps of 10, held to 0 to 100. `SoundSettingsFile(folder)`: `sound.json`; a missing or bad file reads as the default and never throws; a write goes through a temporary file and creates the folder; a failed write is ignored (the setting still applies for the run). The game passes `%LOCALAPPDATA%\MarsTown`; tests pass a temporary folder.
- Sounds play whether or not the window has focus (D6): nothing checks focus.

### Control (FR-009, D5)

`SoundControl` in `MarsTown.Scene`: a box at the right end of the ticker strip, as tall as the strip, drawn only when `SceneOptions.Sound` is set (only the window sets it, so `--render` and the approved golden images are unchanged). It has a speaker shape and the label "Sound on" or "Sound off" with the volume under it ("Volume 50%"). On: one to three wave arcs by volume. Off: a cross beside the speaker. Hover: a second border and a tooltip "M or click: sound on/off; wheel: volume". The ticker text is cut before the box. Mockup: `docs/mockups/2026-12-21/Sound.html` (built under the optimistic image policy, Picard notes item 9).

### Game wiring

- `MapSession` gains `Reads` (a count of colony reads), `LastEvents` (the history JSON of the last read) and `Sound` (the control's state, drawn in the scene); `SceneAt` draws the control's hover.
- `GameSound` (in `MarsTown.Game`) is held by `MapWindow`: `Update(session, now)` decides and plays once per read, resets on a new session, adds the one note to the ticker and keeps the control's state on the session; `Key(session)` toggles (key `M`); `Click(at, session)` and `Wheel(steps, at, session)` act on the control and say whether they took the input; none acts while the project dialog or the beacon panel is open.
- `MonoGameAudio : IAudioPort` builds one `SoundEffect` per kind from the bank and plays it; it is the only device code.
- `MapWindow` calls these in one line each (lesson 2026-12-21 "window logic out of the Game class").

## Risks and notes

- `SoundEffect` needs OpenAL; on a machine without a device MonoGame throws `NoAudioHardwareException` on creation or play; the player's guard turns that into the one note.
- 013 (time-lapse) is Draft: the replay rule is built and tested in the decider; the wiring waits for 013.
- The audible check that the sounds are pleasant is the developer's (the tests check the data only).
