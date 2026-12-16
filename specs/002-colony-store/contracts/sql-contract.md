# Contract: SQL level (direct insert and read, FR-013)

Database: `<git-common-dir>/marstown/colony.db`. An agent that cannot run `marstown` may open it with any SQLite client.

Insert (the only write allowed):

```text
INSERT INTO events (worktree_path, branch, template_version, actor, agent, kind, feature, place_type, message, detail, report)
VALUES (:worktree_path, :branch, 1, :actor, :agent, :kind, :feature, :place_type, :message, :detail, :report_json);
```

`recorded_at` defaults to the store's current UTC time. The BEFORE INSERT triggers reject, with a message naming the problem: invalid JSON, columns that disagree with `report`, missing fields, unknown kind, actor or template version, oversized report, and per-kind rule failures. UPDATE and DELETE on `events` always abort.

Read: select from the views `v_latest_per_agent`, `v_on_feature`, `v_in_worktree`, `v_spec_status`, or from `events` directly. Expiry is read from `settings.expiry_minutes`. See [data-model.md](../data-model.md).
