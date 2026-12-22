# Text a library derives for another feature's display needs its own wiring task

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-a32de9849b4dd7c79

A library can build display text (Carol's ticker lines) that no consumer reads, and every task stays ticked because the tests exercise the library alone. On converge, grep the app project for each derived output the spec says the user sees (ticker, labels, refusals) and add a wiring task when nothing reads it.
