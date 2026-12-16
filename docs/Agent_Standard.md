# Agent standard

How every agent definition and notes file is shaped, and how to add a character. Read it when adding or reviewing a character; the definitions themselves hold the rules agents need.

Every definition in `.claude/agents` has the same shape. An agent's definition holds the rules it needs in order to work, including every download, merge, push and delete rule, because the agent is sure to load it.

- Front matter: `name`, `description`, then `model` and `tools` only where set.
- First line: "You are <Name>. Your job is ... Be terse, plain and factual." Then, for every agent but Picard: "Do what the orchestrator or human tells you. The rules below apply unless they say otherwise. The "Never" list always applies."
- Sections, in this order, leaving out any that do not apply: **Start** (what to read, in prose, the agent's notes last, then what to work on), the agent's own job sections, **Stop**, **GPU**, **Merge**, **Report** (what the report holds; a subagent puts its questions in it), **Never** (the rules that always apply, including merging into `main` and pushing), **Notes**.
- Project facts (paths, commands, filters) live in [Agent_Project.md](Agent_Project.md) for agents that work on code; the others name the few files they need.
- Commits: `<type>: <change> (<name>)`; the notes alone: `docs: <Name> notes`.

Notes: `docs/<Topic>_Notes_<Name>.md`, titled `# <Name> notes`. An agent that keeps a last run has `Last run: <date and time>[, at commit <hash>][ (outcome)]` as the next line (Carol, Scrooge, Xavier). Then a numbered list of general, reusable advice on how to make the agent better, each one or two sentences. Merge repeats and remove what proves wrong. A list of open items, a log or any other record is not notes: it goes in its own file (Picard's, `docs/Orchestration_Open_Items_Picard.md`; Belle's log is `research/log.md`).

## Adding a character

1. When the developer describes the character, add a row to the table and a bullet here with its limits for Picard.
2. Write `.claude/agents/<name>.md` to the standard above, copying the closest existing definition.
3. Add how to start it (model, merging) to the sections below.
4. The agent creates its notes on its first run; name the file in the table.
5. Xavier's next review checks it against the standard.
