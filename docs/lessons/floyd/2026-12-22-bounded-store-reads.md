# Prove bounded store reads with the store's row counter and direct SQL seeding

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-a7d42bc329fb56cb9

`ColonyStore.RowsRead` counts the rows every query read, so a bounded-read fix is red when it reads N rows instead of the expected few. Seed dozens of events with `DirectSql.Insert` inside one `BEGIN`/`COMMIT` on a `TempStore` (link both files into the test project) rather than `Report` per row, which keeps the test fast. The Edit tool can drop a space after `=` at the end of `new_string`; check `git diff` for `=where`-style damage after editing SQL builders.
