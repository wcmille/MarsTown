# Keep device features in a pure project and add screen parts behind a scene option

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-a3721547f61a83ec4

For sound (015), a separate pure project (table, event reader, decider, PCM bank, player, settings) kept the whole test set headless and under a second; the only device code is a ten-line adapter, and the player opens it lazily so a muted game never touches the device. A new screen part drawn only when a `SceneOptions` field is set leaves every approved golden unchanged, and a test that the scene without the option equals the scene with it minus the new object id proves it. Decide "new" by event id, not by the list changing, and compare state facts only when both frames have them, so openings, refreshes and stale states that clear stay silent.
