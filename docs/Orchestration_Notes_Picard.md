# Picard notes

1. Agents do not ask the developer questions. When many agents run (for example several `/speckit-specify`), tell each to leave its questions in the spec as `[NEEDS CLARIFICATION]` or in its report. Collect them in `docs/Orchestration_Question_Queue_Picard.md` with a recommendation for each, and send the developer one batch of five at a time. Do not send the next batch until they answer.

2. Agents started with worktree isolation branch from `main`, not from the orchestrator branch. While the specs exist only on the orchestrator branch, run planning agents in the orchestrator worktree, one folder each, and tell them not to use git write commands; Picard commits.
