# Quickstart: validating Time-lapse

Prerequisites: features 2, 3, 4, 8 and 12 built (their harness, scene renderer, snapshot writer and building visuals); .NET 10 SDK; packages restored from the local cache.

1. Run the fast tests for this feature: `pwsh tools/check.ps1 -Only MarsTown.TimeLapse.Tests`. Expect all green, including the golden-image tests.
2. Playback: the scenario "play sols 1 to 3" in `Scenarios/Us1PlaybackTests` shows three colonies in order that equal the expected JSON, then stops at sol 3 (SC-001).
3. Jump and step: `Scenarios/Us2ControlTests` jumps to sol 7 of 10 and steps back at sol 1 with no error (SC-006).
4. Read-only: `Constraints/ReadOnlyTests` hashes the database file, repo files and snapshot folder before and after a replay and finds no difference (SC-003); `Constraints/GateTests` refuses the four developer-only actions with the time-lapse message (SC-005).
5. Odd snapshots: `Scenarios/Us4OddSnapshotTests` covers zero, one, a damaged file, a newer-version file and a gap (SC-004).
6. By hand (after the panel is built and the mockup approved): open a project folder with several stored snapshots, open the time-lapse, press play, pause, step, jump, and return to the present; confirm the live colony is unchanged.

Expected links check: `node tools/check-md-links.mjs specs/013-time-lapse`.
