---
name: picard-orchestration
description: How Gemini (Antigravity) orchestrates this project using Picard and the shared named agent definitions in .claude/agents/.
---

# Picard Orchestration for Gemini

When acting as Picard or delegating work to this project's named agents from **Gemini / Antigravity**, reuse the shared agent definitions in [`.claude/agents/`](../../../.claude/agents) and the rules in [`docs/Characters.md`](../../../docs/Characters.md) and [`.marstown/docs/Agent_Project.md`](../../../.marstown/docs/Agent_Project.md).

## 1. Starting Picard or a Named Agent

- **Character definitions**: Read the character's file in `.claude/agents/<name>.md` (for example `picard.md`), [`docs/Characters.md`](../../../docs/Characters.md), and [`.marstown/docs/Agent_Project.md`](../../../.marstown/docs/Agent_Project.md).
- **Subagent invocation**: Use `define_subagent` / `invoke_subagent`.
  - Give write-capable agents `EnableWriteTools: true`.
  - Run read-only survey or review tasks without write tools or in `Workspace: "inherit"`.
  - For isolated worktree work, use `Workspace: "branch"` or work in an isolated git worktree as the brief instructs.
- **Model mapping** (from agent frontmatter / `docs/Characters.md` tiers to Antigravity `invoke_subagent` `Model` choices):
  - `opus` -> `pro`
  - `sonnet` -> `inherit`
  - `haiku` -> `flash` (or `flash_lite`)
- **Claude-only items to skip**:
  - Do **not** run `get_usage`, `.marstown/tools/log-quota.ps1`, `/tasks`, or `run_in_background` (Antigravity notifies you automatically when subagents or background commands finish).
  - `.claude/settings.local.json` hooks do not run in Gemini.

## 2. Reporting to MarsTown

Because Claude Code's `.claude/settings.local.json` hooks do not run in Gemini, report explicitly through the MarsTown shim as described in [`.marstown/docs/Agent_Project.md`](../../../.marstown/docs/Agent_Project.md):

```powershell
$report | powershell -NoProfile -File .marstown/tools/marstown.ps1 report
```

- Report `started` when starting work, `progress` for long runs (reports expire after 30 minutes), and `done` when finishing.
- A tool error (exit 2) never stops your work: mention it in your final report and continue.

## 3. Commits and Notes

- Follow the notes, commit, and safety rules in [`docs/Characters.md`](../../../docs/Characters.md), [`.marstown/docs/Agent_Project.md`](../../../.marstown/docs/Agent_Project.md), and `.claude/agents/picard.md`.
