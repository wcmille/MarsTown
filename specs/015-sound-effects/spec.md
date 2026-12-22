# Feature Specification: Sound effects

**Feature Branch**: not applicable (specs are not tied to a branch)

**Created**: 2026-12-16

**Status**: Built (2026-12-21)

**History**: 2026-12-16 Draft. 2026-12-21 the developer said "Build it", which moved the spec to Planned and took the spec's recommendation for each of D1 to D8 (recorded in "Decisions" below). The same day T001-T018 were built on worktree-agent-a3721547f61a83ec4: the MarsTown.Sound project (table, event reader, facts, decider, PCM bank, player, settings), the control in MarsTown.Scene, GameSound and the device adapter in MarsTown.Game, the mockup `docs/mockups/2026-12-21/Sound.html` (optimistic image policy) and `docs/style-guide/sound.md`. Taken here: row 11 (trash) has no event source yet, it is off; the volume line shows also when muted; the time-lapse replay rule is built in the decider and waits for 013 to be wired.

**Input**: User description: "Can you make simple sound effects that play on certain events?" (the developer, 2026-12-16)

**Feature number**: 15 (see the vision, `docs/MarsTown_Vision.md`)

## Dependencies

- Feature 3, Colony model: the colony and its events; sounds are derived read-only from them, as the map is.
- Feature 4, Map, UI shell and Watney's data core: the game window, the game loop's frame, and the messages ticker whose events are the main source of sounds. Also its rule that the game ships no asset files (FR-013).
- Feature 8, Farm and sols: the sol rollover and the test run (green and red).
- Feature 9, Floyd and aliens: alien found and alien dies. Feature 10, Carol and trash: trash events (soft, only if D1 includes them).
- Feature 14 is not needed; sounds for its workplaces are a later addition.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Hear the colony's events (Priority: P1)

The developer leaves MarsTown open while agents work. When something notable happens (an agent starts, a task completes, a test goes red) a short, simple sound plays, so the developer notices without watching the map.

**Why this priority**: It is the whole request.

**Independent Test**: Feed the sound decider a before-colony and an after-colony (or an event script) in the scenario harness, with a fake audio port; check the list of sounds requested.

**Acceptance Scenarios**:

1. **Given** the colony before and after a frame where an agent has started work, **When** the decider runs, **Then** exactly one "agent starts work" sound is requested.
2. **Given** a frame where two tasks complete, **When** the decider runs, **Then** one "task complete" sound is requested for the frame, not two overlapping (see D3).
3. **Given** a frame with no new events, **When** the decider runs, **Then** no sound is requested.
4. **Given** the same events seen again on a later refresh, **When** the decider runs, **Then** no sound is requested for them (each event sounds once).
5. **Given** a test goes red, **When** the decider runs, **Then** the "test red" sound is requested, and it is audibly different from the "test green" sound (low and falling versus high and rising).

---

### User Story 2 - Silence on opening and on history (Priority: P1)

Opening the game on a project with a long history must not play a burst of sounds. Only events that are new since the last frame, while the game runs, make a sound.

**Why this priority**: A noise storm at startup would make the feature unusable.

**Independent Test**: Open the game over a fixture colony with 50 past events: no sound. Then add one event: one sound.

**Acceptance Scenarios**:

1. **Given** a colony with a long history, **When** the game opens, **Then** no sound is requested.
2. **Given** the game is running, **When** one new event arrives, **Then** one sound is requested.
3. **Given** the window was minimized or the frame stalled and 20 events arrived meanwhile, **When** the next frame runs, **Then** at most the capped number of sounds is requested (D3) and the rest are dropped, never queued.
4. **Given** the time-lapse (feature 13) is replaying past sols, **When** it shows them, **Then** no event sounds play (past states are not new events).

---

### User Story 3 - Mute and volume (Priority: P2)

The developer can mute all sounds and set the volume, and the choice is kept for the next run.

**Why this priority**: Sound in a work tool must be switchable off at once.

**Independent Test**: Toggle mute and set volume through the sound settings with a fake audio port; check requested sounds carry volume zero or are not requested, and the setting survives a reload.

**Acceptance Scenarios**:

1. **Given** the sound is muted, **When** an event occurs, **Then** no sound is played (the decider still runs, so unmuting does not replay old events).
2. **Given** the developer sets the volume to 40 percent, **When** a sound is requested, **Then** it carries volume 0.4.
3. **Given** the developer mutes and restarts the game, **When** it opens, **Then** it is still muted.
4. **Given** the mute control is on screen, **When** the developer looks at it, **Then** its state (on or off) is shown by a shape or text, not by color alone, in the style guide's look.

---

### User Story 4 - No sound device, no problem (Priority: P3)

If the machine has no audio device, or the device fails, the game runs exactly as before and says once that sound is unavailable.

**Why this priority**: Sound must never break the game or its tests.

**Independent Test**: Use an audio port that throws; the game loop continues and one notice is recorded.

**Acceptance Scenarios**:

1. **Given** the audio device fails to start, **When** an event occurs, **Then** nothing is played, the game continues, and one note says sound is unavailable (not one per event).
2. **Given** a test run (no audio device), **When** the sound code runs, **Then** it uses the fake port and never touches a device.

---

### Edge Cases

- Many events in one frame: capped and merged (D3); never a long queue of sounds.
- The same event kind repeating quickly (for example an agent reporting every second): a minimum gap per kind (D3) so it does not machine-gun.
- A report the model refuses (Watney declining): sounds only if D1 includes it; default no.
- Events read from stored history after a store refresh or reconnect: not new, so silent (decided by sequence number or timestamp of the last seen event, never by "the list changed").
- The game window is not focused: sounds still play (D6).
- The sound files are never written to the project folder; sounds are generated in memory.
- Agent-written text in an event never reaches the sound code; only the event kind does.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST play a short sound for each event kind the developer has enabled (D1), when that event is new since the last frame.
- **FR-002**: Sounds MUST be derived read-only from the same colony model and events as the map; the sound code MUST NOT write to the store, the repo or the colony.
- **FR-003**: A pure sound decider MUST take the events already seen and the current events and return the sounds to play. It MUST contain no audio device calls. The audio device MUST be behind a port (an interface) with a fake used in tests.
- **FR-004**: Each event MUST sound at most once. On opening, existing history MUST be marked seen and MUST NOT sound.
- **FR-005**: The decider MUST cap sounds per frame and apply a minimum gap per event kind, as decided in D3. Surplus sounds are dropped.
- **FR-006**: The sounds MUST be generated in code (simple synthesized tones and noise as in-memory PCM). The feature MUST NOT require any downloaded, bundled or file asset (consistent with feature 4 FR-013), and no sound file is written to disk.
- **FR-007**: Each event kind MUST have its own sound character, and the success and failure pair (green and red) MUST differ by pitch direction, not only by pitch level.
- **FR-008**: The developer MUST be able to mute and unmute at any time and to set the volume. Both MUST be kept between runs in the game's own settings (not the colony store). Default: D4.
- **FR-009**: The mute control and volume MUST be shown in the window in the style guide's look, with state shown by shape or text and not by color alone, and MUST work by mouse and by one key.
- **FR-010**: If no audio device exists or it fails, the game MUST continue unchanged and MUST say once that sound is unavailable.
- **FR-011**: Sound MUST NOT play for past states: not for the time-lapse, not on opening, not when a stale or missing-data state clears.
- **FR-012**: Tests MUST be fast and headless: no audio device, no real clock, no sleeps. The generated PCM MUST be testable as data (length, peak amplitude within range, no clipping, not silent, and distinct between kinds).
- **FR-013**: Each sound MUST be at most about 0.5 seconds, except where D1 allows a longer one for a sol rollover (at most 1.5 seconds), and MUST start and end at zero amplitude (no clicks).
- **FR-014**: The event-kind-to-sound table MUST live in one data table (kind, character, enabled) so the developer can change it without changing the decider.

### Key Entities

- **Sound event kind**: a named colony event that can have a sound (rows of the table below).
- **Sound decider**: pure logic; input is the last-seen mark and the current events; output is the ordered list of sounds with volume.
- **Audio port**: the interface that plays a named, generated sound at a volume; the game's implementation uses the device, the test fake records requests.
- **Sound bank**: the generated PCM for each kind, made once at startup from the table's recipe.
- **Sound settings**: mute and volume, kept between runs.

## Candidate events and sounds (the developer edits this table)

Which events sound is the developer's choice (D1). "Proposed" is the recommendation; change any cell. Characters are suggestions and are described by recipe so they can be generated in code.

| # | Event | Proposed | Sound character (generated) | Recipe sketch |
|---|---|---|---|---|
| 1 | An agent starts work | Yes | Soft short blip, mid pitch | 0.12 s sine, 440 Hz, fast fade |
| 2 | A feature task completes | Yes | Bright two-note up "ding" | 0.2 s: 660 Hz then 880 Hz sine |
| 3 | A feature reaches done | Yes | Short rising three-note fanfare | 0.45 s: 523, 659, 784 Hz square, soft |
| 4 | An alien (bug) is found | Yes | Warbling alarm blip | 0.3 s sine 600 Hz with 12 Hz wobble |
| 5 | An alien dies (fix lands) | Yes | Quick falling zap plus pop | 0.25 s sweep 900 to 200 Hz, then noise tick |
| 6 | A decision request appears | Yes | Gentle two-tone doorbell | 0.3 s: 784 Hz then 587 Hz sine |
| 7 | A test goes red | Yes | Low falling buzz | 0.3 s sawtooth 220 to 140 Hz |
| 8 | A test goes green | Yes | High rising chirp | 0.2 s sine 600 to 1000 Hz |
| 9 | A sol rolls over | Yes | Soft low chime, longer | 1.0 s sine 262 Hz and 392 Hz with slow decay |
| 10 | Mark Planned (the developer's action) | Maybe | Short confirming click-tone | 0.1 s square 1000 Hz |
| 11 | Trash piles up (Carol) | No | Dull thud | 0.15 s filtered noise burst |
| 12 | Watney declines an action | No | Short low "nope" | 0.15 s square 180 Hz |
| 13 | A house is built or demolished | No | Soft thump | 0.2 s sine 110 Hz, fast decay |

All other events are silent. Sounds for future specs (014 workplaces and later) are added by adding table rows.

## Open decisions for the developer

| ID | Decision | Recommendation |
|---|---|---|
| D1 | Which events sound (the table above) and the character of each. This is the developer's to choose. | Enable rows 1 to 9 only; leave 10 to 13 off. Fewer sounds are easier to live with; more can be added by editing the table. |
| D2 | Technology: MonoGame's `SoundEffect` built from generated PCM bytes (it accepts a byte array, sample rate and channels, so no file or download is needed), versus a third-party audio library (a download and a new dependency, needs the developer's approval) versus writing WAV files to a temp folder. | `SoundEffect` from generated PCM, mono 16-bit 22050 Hz. It is already in MonoGame (used by feature 4), adds no package, and needs no file. Decided by the developer. |
| D3 | Limits: maximum sounds per frame, minimum gap per event kind, and whether simultaneous events of one kind merge. | One sound per kind per frame (merge), at most 3 sounds per frame, at least 250 ms between sounds of the same kind; drop the surplus, never queue. |
| D4 | Is silence the default (muted until the developer turns it on)? | Sound on at 50 percent volume by default is the "feature works" choice, but a work tool surprising the developer with noise is worse; recommend muted by default for the first release, with the mute control visible, and the developer switches it on. The developer decides. |
| D5 | Where the mute and volume controls go and which key. | A small speaker icon with a text label ("Sound on" or "Sound off") at the right end of the messages ticker bar, a click toggles it, key `M`, and mouse wheel over the icon changes volume in steps of 10 percent. Needs a mockup before drawing, like other visuals. |
| D6 | Play sounds while the window is not focused. | Yes: the point is to notice events while doing something else. |
| D7 | Where the settings are stored. | A small settings file in the user's app data folder (not the project folder, not the colony store), so the project stays untouched. |
| D8 | Is a longer sound allowed for the sol rollover (row 9, up to 1.5 s)? | Yes, it is rare. |

## Decisions (2026-12-21, the developer: "Build it"; each is the recommendation above)

- **D1**: rows 1 to 9 of the candidate table are enabled; rows 10 to 13 stay in the table with enabled false.
- **D2**: MonoGame `SoundEffect` built from generated PCM, mono 16-bit 22050 Hz; no package, no file.
- **D3**: one sound per kind per frame (merged), at most 3 sounds per frame, at least 250 ms between sounds of the same kind; the surplus is dropped, never queued.
- **D4**: muted by default for the first release; the mute control is visible.
- **D5**: a speaker icon with a text label ("Sound on" or "Sound off") at the right end of the messages ticker bar; a click toggles, key `M` toggles, the mouse wheel over the icon changes the volume in steps of 10 percent. The state is shown by shape and text, not by color alone.
- **D6**: sounds play while the window is not focused.
- **D7**: the settings are a small file in the user's app data folder (`%LOCALAPPDATA%\MarsTown\sound.json`); the folder is a constructor argument, so tests use a temporary folder; nothing is written in the project folder.
- **D8**: the sol rollover sound may be up to 1.5 seconds.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For every enabled event kind, a scenario with a before and after colony requests exactly one sound of that kind, and a frame with no new events requests none (100 percent of fixture cases).
- **SC-002**: Opening a fixture colony with at least 50 historical events requests zero sounds, then one new event requests one.
- **SC-003**: A frame with 20 new events requests no more sounds than the cap in D3.
- **SC-004**: Every generated sound is non-silent, within sample range with no clipping, starts and ends at zero, and is no longer than its limit; the sounds of any two different kinds are not identical.
- **SC-005**: With mute on, the fake port receives zero play requests for any script; after restart the mute state is as left.
- **SC-006**: With an audio port that throws, the game loop continues and exactly one "sound unavailable" note is recorded.
- **SC-007**: The whole sound test set runs without an audio device and in under 2 seconds.

## Assumptions

- The ticker's events (feature 4) and the colony model (feature 3) give a stable order or sequence number per event, so "new since last frame" can be decided; if some wanted event (for example test red or green) is not yet an event, the sound waits for the spec that makes it one rather than sounding from a polled state, except where D1 chooses a state-change rule (before colony versus after colony).
- The game runs on Windows with the default audio device; no other platform matters (constitution II).
- Generated tones are good enough as "simple sound effects"; better sounds would need assets and the developer's approval of a download, and are out of scope.
- Volume is a game setting and does not change the Windows system volume.
- The look of the sound control follows the style guide, and `docs/style-guide/` gains a short sound note when this is built (Markdown first, constitution IV).
