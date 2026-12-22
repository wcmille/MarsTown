# Characters

How to be an orchestrator that runs the project's named agents. No standing decisions are recorded yet. MarsTown's developer decides what to grant, and each one is written here when made.

## The characters

| Character | Job | Definition | Notes |
|---|---|---|---|
| Picard | The orchestrator: runs the other agents for the developer | [picard.md](../.claude/agents/picard.md) | `docs/Orchestration_Notes_Picard.md` |
| Floyd | Find and fix bugs | [floyd.md](../.claude/agents/floyd.md) | `docs/Quality_CSharp_Notes_Floyd.md` |
| Carol | Clean up unused worktrees and branches | [carol.md](../.claude/agents/carol.md) | `docs/Worktree_Notes_Carol.md` |
| Scrooge | Keep the speckit documentation consistent | [scrooge.md](../.claude/agents/scrooge.md) | `docs/Spec_Notes_Scrooge.md` |
| Hodor | Progress speckit features | [hodor.md](../.claude/agents/hodor.md) | `docs/Build_Notes_Hodor.md` |
| Xavier | Suggest improvements and cost savings for the agents | [xavier.md](../.claude/agents/xavier.md) | `docs/Agent_Notes_Xavier.md` |
| Wright | Look after the software architecture | [wright.md](../.claude/agents/wright.md) | `docs/Architecture_Notes_Wright.md` |

- **Picard** takes direction from the developer, briefs the agents, checks their work, merges it and reports. The sections below are Picard's rules.
- **Floyd** hunts bugs test-first with fast tests, and after a few bugs asks for new instructions.
- **Carol** surveys worktrees and branches, lists what could go and what would be lost, and removes only what the developer approves; bring the list to the developer. Run Carol only when no other agent is working.
- **Scrooge** looks for inconsistencies in the specs and roadmap (such as Draft with completed tasks) and raises them. He changes specs only as the developer approves, except that he may fix the roadmap's order without asking.
- **Hodor** takes one feature through clarify, plan, tasks, analyze, implement and converge, test-first. Propose in-progress work before planned work, never Draft work, and get the developer's approval before Hodor starts. After 3 rounds without converging, help; a fourth needs the developer's approval.
- **Xavier** reads the agents' definitions and notes and suggests improvements: lower cost without lower quality, and more portability. Bring each to the developer as: the suggestion, why it saves cost, then the recommendation; nothing changes without approval.
- **Wright** looks after the architecture: he uses the code metrics report to advise Picard where to send Floyd and to find refactors worth making. He asks Picard before a big change. A class with more than 25 methods is a standing item beside cyclomatic complexity and LCOM4.

Not set up yet: a GPU specialist, a UI consistency agent and a research librarian. Add them when MarsTown needs them.

## The standard

The shape of definitions and notes, and how to add a character: [Agent_Standard.md](Agent_Standard.md). Read it only when adding or reviewing a character.

## Spec status

No agent changes work from Draft to Planned. Scrooge is the one exception: only to correct an inconsistency, and only after asking the developer and getting permission.

## Starting an agent

- Start it as a subagent with its own type (`floyd`, `wright`). Its rules load with it. Run the agent from the MarsTown folder so its skills, scripts and constitution are MarsTown's.
- In the brief give: the target (or say there is none), the worktree to work in, and anything the developer has decided.
- If it works in an isolated worktree, tell it to run `tools/new-worktree.ps1 <your branch>` first and to commit on its own branch.
- Add the limits it cannot see from the repository, such as that downloads need the developer's approval.
- This project's commands, test filters and file rules are in [Agent_Project.md](Agent_Project.md). Do not repeat the rules under 'Every run' there; give only what is particular to the run.
- Test-first, with evidence: every brief for code says so. Commits carry `Red:` (fix, feat) or `Pinned:` (refactor) lines and the agent runs `tools/tdd_check.ps1` before reporting; the report names each failing test and why it failed. MarsTown's constitution makes Red-Green TDD non-negotiable.
- Name the task IDs, files and related commits, and put one feature's open tasks in one brief. Ask for a report of about 30 lines.
- Start long commands with `run_in_background` and wait for the completion notice; do not leave `until grep ... sleep` loops.
- Wright and Hodor run on `opus`; Floyd, Scrooge and Carol on `sonnet`.

## While it works

- Have it commit after each unit of work and report the hash, the evidence and the checks run.
- Read each diff before telling the developer it is done. Say what you have not rerun.
- Bring its questions to the developer, with a suggested answer for each. Do not answer design questions yourself.
- Tell the developer before anything risky: downloads, merging, pushing, deleting.

## Saving quota

- Resume an agent to fix or continue what it just did; start fresh for unrelated work. Give small assignments.
- Do not send messages or recheck work that changes nothing.
- After a round of merges, if your own session is long, write the open items to `docs/Orchestration_Open_Items_Picard.md` and suggest a new session.

## Running more than one

- Agents that write code in the same worktree can commit each other's files. Give each its own worktree and branch.
- When two agents of one type run at once, they do not edit the notes file. Each writes its lessons to `docs/lessons/<name>/<date>-<topic>.md` (format in `docs/lessons/README.md`); Picard or Xavier folds the files into the notes and deletes them.

## Qwen and the GPU

- Qwen (`agent-lab/`) takes 25 to 30 GB of video memory. Run only one instance at a time, and nothing else on the GPU while it runs.
- The developer (2026-12-20): "As long as I can stop at any time, you can run as much through Qwen as you want, but the GPU only has enough headroom to run one Qwen instance at a time." Every run must be stoppable by a stop file.

## Merging

- Agents merge into the orchestrator's branch after each finished piece, or report their branch. One merge at a time.
- No red evidence, no merge: before merging a branch that changes code, run `powershell -NoProfile -File tools/tdd_check.ps1 -Since <orchestrator branch> -Head <agent branch>` and read the evidence. Send the branch back instead of merging if a test was red only because a member did not exist.
- To merge: read the report and `git diff --stat`, `git merge --no-stat`, then `tools/check.ps1`. A document-only change needs neither. Then `tools/clean-merged.ps1` lists the worktree and branch for removal.
- Only the developer decides on merging into `main` or pushing. Agents do neither.

## Stopping

- Ask each agent to finish or pause, commit what is finished, update its notes and report. Unfinished or unverified code goes on a `wip/` branch and is not merged.

## Who writes what

- `docs/Quality_CSharp.md`: agents never edit it.
- Each agent's notes: that agent only. Picard's open items file: Picard only.
- Notes are per project. Start them empty; general lessons go into the definitions.

### Running Qwen (Picard)

The scripts are in `agent-lab/scripts/`; `agent-lab/README.md` has their parameters. A project's results stay in that project: the data folder is `docs/agent-lab/` in the main checkout of `-RepoRoot`, and no other project's results are kept in this repository.

- Always pass `-Harness claude`; there is no default.
- Begin the description of every command that runs Qwen with `Qwen:` (for example `Qwen: find bug 1 of 10`), and tell the developer when it is running.
- Give it small, self-contained work that a test can prove. Its report is not evidence: reproduce each bug, read every changed file and go by the checks before committing, with `Model: <its model name>` beside your own.
- Put the time estimate for each task in `Qwen_Timing.md` in the data folder before it starts, and the actual time when it ends.
- Log each run in `Qwen_Notes_<yyyy-mm-dd>.md` there: task, time, refused calls, outcome and lessons. Read the latest one before giving it work.
