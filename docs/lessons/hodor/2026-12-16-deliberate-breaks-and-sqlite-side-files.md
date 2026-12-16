# Undo a deliberate break from a copy, and expect SQLite side files on reads

Agent: hodor
Date: 2026-12-16
Branch: hodor/005-agent-presence

To show a pin or a data test can fail, copy the file to the scratchpad, break it, run, then copy it back; `git checkout -- <file>` also throws away the file's uncommitted work (it cost a rewrite here). A read-only connection to a SQLite database in WAL mode creates `-wal` and `-shm` side files, so a "reading writes nothing" test must compare the database and repo files without them. When a reader reads only a recent window of events, the oldest event read may continue an unread one: widen the window or make the rule say what it assumes. Look at a candidate golden render before handing it over: it showed a walking figure hidden behind a building that every primitive test had passed, and a draw-order test must compare body primitives only, because labels are drawn after all bodies.
