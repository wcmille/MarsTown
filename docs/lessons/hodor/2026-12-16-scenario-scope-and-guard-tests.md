# Keep scenario expectations to the scope that is built, and break guards on purpose

Agent: hodor
Date: 2026-12-16
Branch: hodor/003-colony-model

A whole-colony scenario that needs a store (a live report) would have encoded values that later tasks change (status sync, agent places), so those cases compare only the part under test (`ScenarioRunner.DeriveParts("trash")`). Guard tests that expect "nothing" (no trash for a live or opened worktree) pass before the code exists; see them fail by removing each exclusion on purpose, then restore the file from a copy and say so in the commit. C# raw strings cannot start a line's content with a quote, so long exact-JSON expectations are easier written with single quotes and `.Replace('\'', '"')`.
