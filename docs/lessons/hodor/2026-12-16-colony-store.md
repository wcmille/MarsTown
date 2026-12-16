# Run the built command the way the user's shell will

Agent: hodor
Date: 2026-12-16
Branch: hodor/002-colony-store

In-process tests of a command miss what the shell does to its input. Running the quickstart against the real exe from Windows PowerShell 5.1 showed that it pipes a UTF-8 byte-order mark and strips double quotes inside native arguments; both broke reports that the tests accepted. Before reporting, run the quickstart steps against the built executable from Windows PowerShell and from bash.

A deliberate break shown to make a passing test fail can expose a different bug: removing the busy timeout surfaced a reader opening the database before its schema existed. Read every failure of a pin run, not only the one you expected.

With SQLite, check INSERT OR REPLACE on any table that must be append-only: it deletes the old row without firing delete triggers unless recursive triggers are on.

Brief paths can be wrong: this run's worktree was nested under the orchestrator's worktree, not where the brief named it. Check `git worktree list` before creating one.
