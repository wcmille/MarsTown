-- Colony store schema, version 1 (specs/002-colony-store/data-model.md).
-- Applied once per database inside one IMMEDIATE transaction; every statement is idempotent.

CREATE TABLE IF NOT EXISTS template_versions (
    version INTEGER PRIMARY KEY
);
INSERT OR IGNORE INTO template_versions (version) VALUES (1);

CREATE TABLE IF NOT EXISTS settings (
    key   TEXT PRIMARY KEY,
    value TEXT NOT NULL
);
INSERT OR IGNORE INTO settings (key, value) VALUES ('expiry_minutes', '30');

CREATE TABLE IF NOT EXISTS events (
    id               INTEGER PRIMARY KEY AUTOINCREMENT,
    recorded_at      TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
    worktree_path    TEXT NOT NULL,
    branch           TEXT NOT NULL,
    template_version INTEGER NOT NULL REFERENCES template_versions (version),
    actor            TEXT NOT NULL,
    agent            TEXT NOT NULL,
    kind             TEXT NOT NULL,
    feature          TEXT,
    place_type       TEXT,
    message          TEXT,
    detail           TEXT,
    report           TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_events_agent ON events (agent);
CREATE INDEX IF NOT EXISTS ix_events_feature ON events (feature);
CREATE INDEX IF NOT EXISTS ix_events_worktree_path ON events (worktree_path);
CREATE INDEX IF NOT EXISTS ix_events_recorded_at ON events (recorded_at);

PRAGMA user_version = 1;
