# Lessons

One file per agent run, so two agents of the same name never edit the same file.

Path: `docs/lessons/<agent>/<yyyy-mm-dd>-<topic>.md`, with `<agent>` one of carol, floyd, hodor, picard, scrooge, wright, xavier. Lowercase topic with hyphens.

```
# One-line title of the lesson

Agent: floyd
Date: 2026-12-15
Branch: the branch the run committed on

What you learned, why it matters, and how to apply it. A few lines.
```

Rules:
- Write your lessons here, not in the agent's notes file, when other agents of your name may be running. `LessonFilesTests` checks the shape.
- Do not edit another run's file.
- A consolidation pass (Picard or Xavier) folds lessons into the agent's notes file and deletes the folded files.
