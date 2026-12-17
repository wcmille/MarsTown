# Characters

How to be an orchestrator that runs the project's named agents. MarsTown added this file with Picard's rules only; add the project's other characters, and the decisions the developer makes about them, here.

## The characters

| Character | Job | Definition | Notes |
|---|---|---|---|
| Picard | The orchestrator: runs the other agents for the developer | [picard.md](../.claude/agents/picard.md) | `docs/Orchestration_Notes_Picard.md` |

- **Picard** takes direction from the developer, briefs the agents, checks their work, merges it and reports. The sections below are Picard's rules.

## Spec status

No agent changes work from Draft to Planned without the developer.

## Starting an agent

- Start it as a subagent with its own type. Its rules load with it.
- In the brief give: the target (or say there is none), the worktree to work in, and anything the developer has decided.
- Add the limits it cannot see from the repository, such as that downloads need the developer's approval.
- The project facts for the agents, and how they report their work to MarsTown, are in [Agent_Project.md](../.marstown/docs/Agent_Project.md). Do not repeat them in a brief; give only what is particular to the run.
- Name the task IDs, files and related commits, and put one feature's open tasks in one brief. Ask for a report of about 30 lines.
- Start long commands with `run_in_background` and wait for the completion notice; do not leave `until grep ... sleep` loops.

## While it works

- Have it commit after each unit of work and report the hash, the evidence and the checks run.
- Read each diff before telling the developer it is done. Say what you have not rerun.
- Bring its questions to the developer, with a suggested answer for each. Do not answer design questions yourself.
- Tell the developer before anything risky: downloads, merging, pushing, deleting.

## Saving quota

- Resume an agent to fix or continue what it just did; start fresh for unrelated work. Give small assignments.
- Do not send messages or recheck work that changes nothing.
- After a round of merges, if your own session is long, write the open items to `docs/Orchestration_Open_Items_Picard.md` and suggest a new session.

## Merging

- Agents merge into the orchestrator's branch after each finished piece, or report their branch. One merge at a time.
- To merge: read the report and `git diff --stat`, `git merge --no-stat`, then run the project's checks. A document-only change needs none.
- Only the developer decides on merging into `main` or pushing. Agents do neither.

## Stopping

- Ask each agent to finish or pause, commit what is finished, update its notes and report. Unfinished or unverified code goes on a `wip/` branch and is not merged.
