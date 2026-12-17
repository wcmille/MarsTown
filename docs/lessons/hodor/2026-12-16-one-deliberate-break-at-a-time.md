# Apply one deliberate break at a time, and check a spec already requires what you are asked to wire

Agent: hodor
Date: 2026-12-16
Branch: hodor/sync-at-launch

Two deliberate breaks applied together (a sync in the render path and one in the folder source) made the render pin fail for the wrong reason: its setup used the folder source, so the write landed before the test counted events. Apply each break alone and read which assertion failed. Before wiring a "missing" behavior, search the spec: 003 FR-014 already required the sync at open and at Start new day, and `ColonyOpener.Open(folder, reader, writer, clock)` already did it; only the game never called it, so the fix was a caller, not new rules.
