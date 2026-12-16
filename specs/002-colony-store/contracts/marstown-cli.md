# Contract: `marstown` command (report, query)

All output is one JSON document on stdout. Input JSON comes from `--json <text>` or standard input.

Exit codes: 0 stored or answered; 1 report rejected; 2 tool error (no repository found, database locked or missing for a write, bad arguments).

## `marstown report`

Input: a report (see [report-template-v1.schema.json](report-template-v1.schema.json)). Worktree path and branch come from the current directory, not from the report.

Output stored: `{"status":"stored","event_id":123,"recorded_at":"2026-12-16T10:00:00.000Z"}`

Output rejected: `{"status":"rejected","reasons":[{"field":"agent","message":"required field 'agent' is missing"}]}` Unknown version reasons list the accepted versions; unknown kind reasons list the allowed kinds; not-JSON gives `{"field":"$","message":"not valid JSON"}`. Nothing is stored.

Output error: `{"status":"error","message":"no git repository found"}`.

## `marstown query`

Options (combine filters with AND; all optional):
- `--view <name>`: `agents-now` (latest per agent), `on-feature`, `in-worktree`, `spec-status` (with `--status Draft|Planned` to filter, answering "which specs are Planned?"); and from template version 2 `open-questions`, `pending-decisions` (rows add `deferred`), `decisions` and `pending-actions` (rows add `actionable` and `acted_on`), `subject-state` (rows add `subject`, `subject_agent`, `state`); see [template-v2.md](template-v2.md) section 7.
- `--on-feature <feature>`: is anyone on this feature.
- `--in-worktree <path>`: is anyone in this worktree.
- `--history` with `--agent`, `--worktree`, `--branch`, `--feature`, `--place-type`, `--kind`, `--since`, `--until`: events oldest first. An unknown `--kind` is a tool error (exit 2).
- Expiry is the one `settings` value (30 minutes); there is no per-query override.

Every event row includes `place_type` (null when the report named none).

Output: `{"status":"ok","query":"on-feature","rows":[...],"skipped":[...]}`. For on-feature and in-worktree, `answer` is `"nobody"` or `"on it"` and each row has `agent`, `worktree_path`, `branch`, `last_report_at`. `skipped` lists rows with a newer template version than the tool knows. A missing database returns `rows: []`, never an error.

`marstown --help` and `marstown <subcommand> --help` print the template fields and kinds (SC-006).
