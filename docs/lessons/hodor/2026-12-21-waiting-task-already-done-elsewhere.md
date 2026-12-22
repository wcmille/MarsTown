# A task that waits on another spec may already be done by it

Agent: hodor
Date: 2026-12-21
Branch: worktree-agent-a208730fbbe834563

Before building a task that "waits for" another spec's task, read `git log` on the files it names (goldens, constants, docs): the other spec's Hodor may have done its parts already (here 004 re-rendered and promoted all seven alien goldens). Verify by running the tests and leave only the part that needs the developer, so no duplicate candidates are rendered.
