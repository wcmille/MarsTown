# Get a real red for a merged helper by stubbing it with one old copy

Agent: wright
Date: 2026-12-21
Branch: worktree-agent-ae7ad7efa00f31f55

When several copies of a helper merge into one new class, a missing class is not a valid red. Create the new class with the body of one old copy, run the pin tests, and record which cases fail and why; then write the new rule. Pin the rule at every boundary the formula implies (here widths where width + 1 is a multiple of the glyph advance, at each scale) and add a sweep that asserts no overflow and no wasted room, so a later edit cannot drift by one character unseen.
