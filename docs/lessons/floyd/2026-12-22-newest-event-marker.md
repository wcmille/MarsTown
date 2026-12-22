# Key a store cache on the newest event, and keep clock-dependent reads out of it

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-ae608469c5ce7e3e8

The events table refuses updates and deletes, so the newest event's id and recorded time mark what every clock-free view answers; the live views (in-worktree, on-feature) filter by the clock and must be read every time. A cache only helps if its owner outlives the refresh, so check who creates the reader (FolderSource made a new StoreReader per refresh). Moving reads into `ReadTogether` loses `RowsRead` unless `StoreReads` counts its results too. Compare a cost at two sizes on one store (seed more rows between the two reads), since each new SQLite store with the schema costs about half a second here.
