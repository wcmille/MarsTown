# Contract: SQL level (direct insert and read, FR-013)

Database: `<git-common-dir>/marstown/colony.db`. An agent that cannot run `marstown` may open it with any SQLite client.

Insert (the only write allowed):

```text
INSERT INTO events (worktree_path, branch, template_version, actor, agent, kind, feature, place_type, message, detail, report)
VALUES (:worktree_path, :branch, 1, :actor, :agent, :kind, :feature, :place_type, :message, :detail, :report_json);
```

`recorded_at` defaults to the store's current UTC time. The BEFORE INSERT triggers reject, with a message naming the problem: invalid JSON, columns that disagree with `report`, missing fields, unknown kind, actor or template version, oversized report, and per-kind rule failures, including every template version 2 detail rule of [template-v2.md](template-v2.md) and its first-recorded-wins checks ("already handled"). UPDATE and DELETE on `events` always abort. Leave `id` to the store: an existing id (including through INSERT OR REPLACE) or one below a stored id is refused.

Read: select from the views `v_latest_per_agent`, `v_latest_per_agent_feature`, `v_latest_per_agent_worktree`, `v_on_feature`, `v_in_worktree`, `v_spec_status`, and from template version 2 `v_open_questions`, `v_pending_decisions`, `v_decisions`, `v_pending_actions`, `v_state_events`, `v_subject_state`, or from `events` directly. A store written by the version 1 tool is migrated to schema 2 (the events table rebuilt with every row unchanged) by the first write or read of the new tool. The expiry views measure age at the database's own clock. Expiry is read from `settings.expiry_minutes`. See [data-model.md](../data-model.md).
