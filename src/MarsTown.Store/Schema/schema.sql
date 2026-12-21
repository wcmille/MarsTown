-- Colony store schema, version 2 (specs/002-colony-store/data-model.md, contracts/template-v2.md).
-- Applied once per database inside one IMMEDIATE transaction; every statement is idempotent.
-- The tables come before the line '-- @derived'; everything after it is derived (triggers, indexes, views) and is
-- dropped and created again when an older store is migrated.

CREATE TABLE IF NOT EXISTS template_versions (
    version INTEGER PRIMARY KEY
);
INSERT OR IGNORE INTO template_versions (version) VALUES (1);
INSERT OR IGNORE INTO template_versions (version) VALUES (2);

CREATE TABLE IF NOT EXISTS settings (
    key   TEXT PRIMARY KEY,
    value TEXT NOT NULL
);
INSERT OR IGNORE INTO settings (key, value) VALUES ('expiry_minutes', '30');

-- The table checks are a backstop: the insert trigger below checks first, with messages naming the problem.
CREATE TABLE IF NOT EXISTS events (
    id               INTEGER PRIMARY KEY AUTOINCREMENT,
    recorded_at      TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
    worktree_path    TEXT NOT NULL,
    branch           TEXT NOT NULL,
    template_version INTEGER NOT NULL REFERENCES template_versions (version),
    actor            TEXT NOT NULL CONSTRAINT actor CHECK (actor IN ('commander', 'watney', 'agent')),
    agent            TEXT NOT NULL CONSTRAINT agent CHECK (length(agent) BETWEEN 1 AND 64),
    kind             TEXT NOT NULL CONSTRAINT kind CHECK (kind IN ('started', 'progress', 'done', 'question', 'bug_found', 'decision', 'narration', 'spec_status',
                                                    'answer', 'decision_request', 'decision_acted', 'test_result', 'alien_closed',
                                                    'suggestion', 'finding', 'resolved')),
    feature          TEXT,
    place_type       TEXT,
    message          TEXT,
    detail           TEXT CONSTRAINT detail CHECK (detail IS NULL OR json_valid(detail)),
    report           TEXT NOT NULL CONSTRAINT report CHECK (json_valid(report) AND length(CAST(report AS BLOB)) <= 65536)
);

-- @derived

-- Template version 1 rules, in the same order and with the same messages as ReportValidator (FR-005, FR-013).
-- Each message starts with the field it names.
CREATE TRIGGER IF NOT EXISTS events_check_insert BEFORE INSERT ON events
BEGIN
    -- INSERT OR REPLACE would delete the old row without firing the delete trigger.
    SELECT RAISE(ABORT, 'id: an event id is set by the store and must be new (events are append-only)')
     WHERE EXISTS (SELECT 1 FROM events WHERE id = NEW.id);

    SELECT RAISE(ABORT, '$: report is larger than 65536 bytes')
     WHERE length(CAST(NEW.report AS BLOB)) > 65536;
    SELECT RAISE(ABORT, '$: not valid JSON')
     WHERE typeof(NEW.report) <> 'text' OR NOT json_valid(NEW.report);
    SELECT RAISE(ABORT, '$: report must be a JSON object')
     WHERE json_type(NEW.report) <> 'object';

    SELECT RAISE(ABORT, key || ': unknown field ''' || key || '''; allowed fields: template_version, actor, agent, kind, feature, place_type, message, detail')
      FROM (SELECT key FROM json_each(NEW.report)
             WHERE key NOT IN ('template_version', 'actor', 'agent', 'kind', 'feature', 'place_type', 'message', 'detail')
             ORDER BY id LIMIT 1);
    SELECT RAISE(ABORT, key || ': duplicate field ''' || key || '''')
      FROM (SELECT key FROM json_each(NEW.report) GROUP BY key HAVING count(*) > 1 ORDER BY min(id) LIMIT 1);

    SELECT RAISE(ABORT, 'template_version: required field ''template_version'' is missing')
     WHERE json_type(NEW.report, '$.template_version') IS NULL;
    SELECT RAISE(ABORT, 'template_version: ''template_version'' must be an integer')
     WHERE json_type(NEW.report, '$.template_version') <> 'integer';
    SELECT RAISE(ABORT, 'template_version: unknown template version ' || json_extract(NEW.report, '$.template_version')
                        || '; accepted versions: ' || (SELECT group_concat(version, ', ') FROM (SELECT version FROM template_versions ORDER BY version)))
     WHERE NOT EXISTS (SELECT 1 FROM template_versions WHERE version = json_extract(NEW.report, '$.template_version'));

    SELECT RAISE(ABORT, 'actor: required field ''actor'' is missing')
     WHERE json_type(NEW.report, '$.actor') IS NULL;
    SELECT RAISE(ABORT, 'actor: ''actor'' must be a string')
     WHERE json_type(NEW.report, '$.actor') <> 'text';
    SELECT RAISE(ABORT, 'actor: unknown actor ''' || json_extract(NEW.report, '$.actor') || '''; allowed actors: commander, watney, agent')
     WHERE json_extract(NEW.report, '$.actor') NOT IN ('commander', 'watney', 'agent');

    SELECT RAISE(ABORT, 'agent: required field ''agent'' is missing')
     WHERE json_type(NEW.report, '$.agent') IS NULL;
    SELECT RAISE(ABORT, 'agent: ''agent'' must be a string')
     WHERE json_type(NEW.report, '$.agent') <> 'text';
    SELECT RAISE(ABORT, 'agent: ''agent'' must not be blank')
     WHERE trim(json_extract(NEW.report, '$.agent'), ' ' || char(9, 10, 13)) = '';
    SELECT RAISE(ABORT, 'agent: ''agent'' must be at most 64 characters')
     WHERE length(json_extract(NEW.report, '$.agent')) > 64;

    SELECT RAISE(ABORT, 'kind: required field ''kind'' is missing')
     WHERE json_type(NEW.report, '$.kind') IS NULL;
    SELECT RAISE(ABORT, 'kind: ''kind'' must be a string')
     WHERE json_type(NEW.report, '$.kind') <> 'text';
    SELECT RAISE(ABORT, 'kind: unknown kind ''' || json_extract(NEW.report, '$.kind')
                        || '''; allowed kinds: started, progress, done, question, bug_found, decision, narration, spec_status, answer, decision_request, decision_acted, test_result, alien_closed, suggestion, finding, resolved')
     WHERE json_extract(NEW.report, '$.kind') NOT IN ('started', 'progress', 'done', 'question', 'bug_found', 'decision', 'narration', 'spec_status',
                                                    'answer', 'decision_request', 'decision_acted', 'test_result', 'alien_closed',
                                                    'suggestion', 'finding', 'resolved');
    SELECT RAISE(ABORT, 'kind: kind ''' || json_extract(NEW.report, '$.kind') || ''' needs template_version 2')
     WHERE json_extract(NEW.report, '$.template_version') < 2
       AND json_extract(NEW.report, '$.kind') IN ('answer', 'decision_request', 'decision_acted', 'test_result', 'alien_closed',
                                                'suggestion', 'finding', 'resolved');

    SELECT RAISE(ABORT, 'feature: ''feature'' must be a string')
     WHERE json_type(NEW.report, '$.feature') <> 'text';
    SELECT RAISE(ABORT, 'feature: ''feature'' must not be blank')
     WHERE trim(json_extract(NEW.report, '$.feature'), ' ' || char(9, 10, 13)) = '';
    SELECT RAISE(ABORT, 'feature: ''feature'' must be at most 128 characters')
     WHERE length(json_extract(NEW.report, '$.feature')) > 128;

    SELECT RAISE(ABORT, 'place_type: ''place_type'' must be a string')
     WHERE json_type(NEW.report, '$.place_type') <> 'text';
    SELECT RAISE(ABORT, 'place_type: ''place_type'' must not be blank')
     WHERE trim(json_extract(NEW.report, '$.place_type'), ' ' || char(9, 10, 13)) = '';
    SELECT RAISE(ABORT, 'place_type: ''place_type'' must be at most 64 characters')
     WHERE length(json_extract(NEW.report, '$.place_type')) > 64;

    SELECT RAISE(ABORT, 'message: ''message'' must be a string')
     WHERE json_type(NEW.report, '$.message') <> 'text';
    SELECT RAISE(ABORT, 'message: ''message'' must be at most 2000 characters')
     WHERE length(json_extract(NEW.report, '$.message')) > 2000;

    SELECT RAISE(ABORT, 'detail: ''detail'' must be an object')
     WHERE json_type(NEW.report, '$.detail') <> 'object';
    SELECT RAISE(ABORT, 'detail.' || key || ': duplicate field ''detail.' || key || '''')
      FROM (SELECT key FROM json_each(NEW.report, '$.detail') GROUP BY key HAVING count(*) > 1 ORDER BY min(id) LIMIT 1);

    -- Kind spec_status (FR-020).
    SELECT RAISE(ABORT, 'feature: required field ''feature'' is missing for kind ''spec_status''')
     WHERE json_extract(NEW.report, '$.kind') = 'spec_status' AND json_type(NEW.report, '$.feature') IS NULL;
    SELECT RAISE(ABORT, 'detail: required field ''detail'' is missing for kind ''spec_status''')
     WHERE json_extract(NEW.report, '$.kind') = 'spec_status' AND json_type(NEW.report, '$.detail') IS NULL;
    SELECT RAISE(ABORT, 'detail.status: required field ''detail.status'' is missing for kind ''spec_status''')
     WHERE json_extract(NEW.report, '$.kind') = 'spec_status' AND json_type(NEW.report, '$.detail.status') IS NULL;
    SELECT RAISE(ABORT, 'detail.status: ''detail.status'' must be a string')
     WHERE json_extract(NEW.report, '$.kind') = 'spec_status' AND json_type(NEW.report, '$.detail.status') <> 'text';
    SELECT RAISE(ABORT, 'detail.status: unknown status ''' || json_extract(NEW.report, '$.detail.status') || '''; allowed statuses: Draft, Planned')
     WHERE json_extract(NEW.report, '$.kind') = 'spec_status' AND json_extract(NEW.report, '$.detail.status') NOT IN ('Draft', 'Planned');
    SELECT RAISE(ABORT, 'detail.changed_by: ''detail.changed_by'' must be a string')
     WHERE json_extract(NEW.report, '$.kind') = 'spec_status' AND json_type(NEW.report, '$.detail.changed_by') <> 'text';
    SELECT RAISE(ABORT, 'detail.changed_at: ''detail.changed_at'' must be a string')
     WHERE json_extract(NEW.report, '$.kind') = 'spec_status' AND json_type(NEW.report, '$.detail.changed_at') <> 'text';

    -- Template version 2 detail rules (contract section 4), generated from DetailRules.cs when the schema is loaded.
    -- {detail-rules}

    -- Direct inserts only: the worktree key, and columns that must repeat the report.
    SELECT RAISE(ABORT, 'worktree_path: ''worktree_path'' must not be blank')
     WHERE NEW.worktree_path IS NULL OR trim(NEW.worktree_path, ' ' || char(9, 10, 13)) = '';
    SELECT RAISE(ABORT, 'branch: ''branch'' must not be blank')
     WHERE NEW.branch IS NULL OR trim(NEW.branch, ' ' || char(9, 10, 13)) = '';
    SELECT RAISE(ABORT, 'template_version: column ''template_version'' does not match the report')
     WHERE NEW.template_version IS NOT json_extract(NEW.report, '$.template_version');
    SELECT RAISE(ABORT, 'actor: column ''actor'' does not match the report')
     WHERE NEW.actor IS NOT json_extract(NEW.report, '$.actor');
    SELECT RAISE(ABORT, 'agent: column ''agent'' does not match the report')
     WHERE NEW.agent IS NOT json_extract(NEW.report, '$.agent');
    SELECT RAISE(ABORT, 'kind: column ''kind'' does not match the report')
     WHERE NEW.kind IS NOT json_extract(NEW.report, '$.kind');
    SELECT RAISE(ABORT, 'feature: column ''feature'' does not match the report')
     WHERE NEW.feature IS NOT json_extract(NEW.report, '$.feature');
    SELECT RAISE(ABORT, 'place_type: column ''place_type'' does not match the report')
     WHERE NEW.place_type IS NOT json_extract(NEW.report, '$.place_type');
    SELECT RAISE(ABORT, 'message: column ''message'' does not match the report')
     WHERE NEW.message IS NOT json_extract(NEW.report, '$.message');
    SELECT RAISE(ABORT, 'detail: column ''detail'' does not match the report')
     WHERE (CASE WHEN NEW.detail IS NULL THEN NULL WHEN json_valid(NEW.detail) THEN json(NEW.detail) ELSE '' END)
           IS NOT json_extract(NEW.report, '$.detail');

    -- Version 2 rules that need other events (contract 4.5, 4.7, 4.9, 4.10).
    SELECT RAISE(ABORT, 'detail.replaces_event_id: ''detail.replaces_event_id'' names no earlier event: '
                        || json_extract(NEW.report, '$.detail.replaces_event_id'))
     WHERE json_extract(NEW.report, '$.template_version') >= 2 AND json_extract(NEW.report, '$.kind') = 'narration'
       AND json_type(NEW.report, '$.detail.replaces_event_id') = 'integer'
       AND NOT EXISTS (SELECT 1 FROM events WHERE id = json_extract(NEW.report, '$.detail.replaces_event_id'));

    -- First recorded wins: an answer needs an open desk question (no detail.request, no answer yet).
    SELECT RAISE(ABORT, 'detail.question_id: ''detail.question_id'' already handled: no open question '
                        || json_extract(NEW.report, '$.detail.question_id'))
     WHERE json_extract(NEW.report, '$.template_version') >= 2 AND json_extract(NEW.report, '$.kind') = 'answer'
       AND json_type(NEW.report, '$.detail.question_id') = 'integer'
       AND NOT EXISTS (
           SELECT 1 FROM events q
            WHERE q.id = json_extract(NEW.report, '$.detail.question_id') AND q.kind = 'question'
              AND json_type(q.detail, '$.request') IS NULL
              AND NOT EXISTS (SELECT 1 FROM events a
                               WHERE a.kind = 'answer' AND json_extract(a.detail, '$.question_id') = q.id));

    -- First recorded wins: an approve or reject (decision shape 2) needs a decision request with no approve or reject yet.
    SELECT RAISE(ABORT, 'detail.request_id: ''detail.request_id'' already handled: no open decision request '
                        || json_extract(NEW.report, '$.detail.request_id'))
     WHERE json_extract(NEW.report, '$.template_version') >= 2 AND json_extract(NEW.report, '$.kind') = 'decision'
       AND json_type(NEW.report, '$.detail.refused') IS NULL
       AND json_extract(NEW.report, '$.detail.choice') IN ('approve', 'reject')
       AND json_type(NEW.report, '$.detail.request_id') = 'integer'
       AND NOT EXISTS (
           SELECT 1 FROM events r
            WHERE r.id = json_extract(NEW.report, '$.detail.request_id') AND r.kind = 'decision_request'
              AND NOT EXISTS (SELECT 1 FROM events d
                               WHERE d.kind = 'decision' AND d.template_version >= 2 AND json_type(d.detail, '$.refused') IS NULL
                                 AND json_extract(d.detail, '$.choice') IN ('approve', 'reject')
                                 AND json_extract(d.detail, '$.request_id') = r.id));

    -- First recorded wins: decision_acted needs an approve or reject decision not acted on yet.
    SELECT RAISE(ABORT, 'detail.decision_id: ''detail.decision_id'' already handled: no open approve or reject decision '
                        || json_extract(NEW.report, '$.detail.decision_id'))
     WHERE json_extract(NEW.report, '$.template_version') >= 2 AND json_extract(NEW.report, '$.kind') = 'decision_acted'
       AND json_type(NEW.report, '$.detail.decision_id') = 'integer'
       AND NOT EXISTS (
           SELECT 1 FROM events d
            WHERE d.id = json_extract(NEW.report, '$.detail.decision_id') AND d.kind = 'decision' AND d.template_version >= 2
              AND json_type(d.detail, '$.refused') IS NULL AND json_extract(d.detail, '$.choice') IN ('approve', 'reject')
              AND NOT EXISTS (SELECT 1 FROM events a
                               WHERE a.kind = 'decision_acted' AND json_extract(a.detail, '$.decision_id') = d.id));
END;

-- Ids keep the recorded order: an explicit id must be above every stored one.
CREATE TRIGGER IF NOT EXISTS events_check_order AFTER INSERT ON events
BEGIN
    SELECT RAISE(ABORT, 'id: an event id is set by the store and must be new (events are append-only)')
     WHERE NEW.id <= (SELECT coalesce(max(id), NEW.id - 1) FROM events WHERE id <> NEW.id);
END;

-- Append-only (FR-007, research R4).
CREATE TRIGGER IF NOT EXISTS events_no_update BEFORE UPDATE ON events
BEGIN
    SELECT RAISE(ABORT, 'events are append-only');
END;

CREATE TRIGGER IF NOT EXISTS events_no_delete BEFORE DELETE ON events
BEGIN
    SELECT RAISE(ABORT, 'events are append-only');
END;

CREATE INDEX IF NOT EXISTS ix_events_agent ON events (agent);
CREATE INDEX IF NOT EXISTS ix_events_feature ON events (feature);
CREATE INDEX IF NOT EXISTS ix_events_worktree_path ON events (worktree_path);
CREATE INDEX IF NOT EXISTS ix_events_recorded_at ON events (recorded_at);
CREATE INDEX IF NOT EXISTS ix_events_kind ON events (kind);

-- The current picture (data-model.md, views). Presence kinds put an agent on a feature or in a worktree,
-- done takes it off; narration and spec_status do neither. A report is expired when its age is
-- settings.expiry_minutes or more, measured here at the database's current time; the tools apply the
-- same rule with their own clock (plan A2).
-- Kinds that are not "an agent is at a place" (contract section 7) are skipped by every presence view.
CREATE VIEW IF NOT EXISTS v_latest_per_agent AS
SELECT e.* FROM events e
 WHERE e.id = (SELECT max(x.id) FROM events x
                WHERE x.agent = e.agent
                  AND x.kind NOT IN ('answer', 'decision_acted', 'test_result', 'alien_closed', 'resolved'));

CREATE VIEW IF NOT EXISTS v_latest_per_agent_feature AS
SELECT e.* FROM events e
 WHERE e.id = (SELECT max(x.id) FROM events x
                WHERE x.agent = e.agent AND x.feature = e.feature
                  AND x.kind IN ('started', 'progress', 'question', 'bug_found', 'decision', 'done',
                                 'suggestion', 'finding', 'decision_request'));

CREATE VIEW IF NOT EXISTS v_latest_per_agent_worktree AS
SELECT e.* FROM events e
 WHERE e.id = (SELECT max(x.id) FROM events x
                WHERE x.agent = e.agent AND x.worktree_path = e.worktree_path
                  AND x.kind IN ('started', 'progress', 'question', 'bug_found', 'decision', 'done',
                                 'suggestion', 'finding', 'decision_request'));

CREATE VIEW IF NOT EXISTS v_on_feature AS
SELECT * FROM v_latest_per_agent_feature
 WHERE kind <> 'done'
   AND recorded_at > strftime('%Y-%m-%dT%H:%M:%fZ', 'now', '-' || (SELECT value FROM settings WHERE key = 'expiry_minutes') || ' minutes');

CREATE VIEW IF NOT EXISTS v_in_worktree AS
SELECT * FROM v_latest_per_agent_worktree
 WHERE kind <> 'done'
   AND recorded_at > strftime('%Y-%m-%dT%H:%M:%fZ', 'now', '-' || (SELECT value FROM settings WHERE key = 'expiry_minutes') || ' minutes');

-- The replicated spec status (FR-020): the latest spec_status event per feature. The spec file stays the authority.
CREATE VIEW IF NOT EXISTS v_spec_status AS
SELECT e.id AS event_id, e.template_version, e.feature,
       json_extract(e.detail, '$.status') AS status,
       json_extract(e.detail, '$.changed_by') AS changed_by,
       json_extract(e.detail, '$.changed_at') AS changed_at,
       e.worktree_path, e.branch, e.agent, e.recorded_at
  FROM events e
 WHERE e.kind = 'spec_status'
   AND e.id = (SELECT max(x.id) FROM events x WHERE x.kind = 'spec_status' AND x.feature = e.feature);

-- Version 2 views (contract section 7). A decision has shape 2 (a developer choice) when its detail has "choice"
-- and no "refused", and shape 5 (a state event) when it has "state" and none of refused, choice, type, approval.
CREATE VIEW IF NOT EXISTS v_open_questions AS
SELECT q.* FROM events q
 WHERE q.kind = 'question' AND json_type(q.detail, '$.request') IS NULL
   AND NOT EXISTS (SELECT 1 FROM events a WHERE a.kind = 'answer' AND json_extract(a.detail, '$.question_id') = q.id);

CREATE VIEW IF NOT EXISTS v_decisions AS
SELECT d.*,
       json_extract(d.detail, '$.choice') AS choice,
       json_extract(d.detail, '$.request_id') AS request_id,
       json_extract(d.detail, '$.choice') IN ('approve', 'reject') AS actionable,
       EXISTS (SELECT 1 FROM events a WHERE a.kind = 'decision_acted' AND json_extract(a.detail, '$.decision_id') = d.id) AS acted_on
  FROM events d
 WHERE d.kind = 'decision' AND d.template_version >= 2
   AND json_type(d.detail, '$.refused') IS NULL AND json_type(d.detail, '$.choice') IS NOT NULL;

CREATE VIEW IF NOT EXISTS v_pending_actions AS
SELECT * FROM v_decisions WHERE actionable AND NOT acted_on;

CREATE VIEW IF NOT EXISTS v_pending_decisions AS
SELECT r.*,
       coalesce((SELECT d.choice = 'defer' FROM v_decisions d WHERE d.request_id = r.id ORDER BY d.id DESC LIMIT 1), 0) AS deferred
  FROM events r
 WHERE r.kind = 'decision_request'
   AND NOT EXISTS (SELECT 1 FROM v_decisions d WHERE d.request_id = r.id AND d.actionable);

CREATE VIEW IF NOT EXISTS v_state_events AS
SELECT s.*,
       json_extract(s.detail, '$.subject') AS subject,
       json_extract(s.detail, '$.agent') AS subject_agent,
       json_extract(s.detail, '$.state') AS state
  FROM events s
 WHERE s.kind = 'decision' AND s.template_version >= 2
   AND json_type(s.detail, '$.refused') IS NULL AND json_type(s.detail, '$.choice') IS NULL
   AND json_type(s.detail, '$.type') IS NULL AND json_type(s.detail, '$.approval') IS NULL
   AND json_type(s.detail, '$.state') IS NOT NULL;

-- The latest state per (subject, agent): a house or the facility whose latest state is destroyed is hidden by readers.
CREATE VIEW IF NOT EXISTS v_subject_state AS
SELECT s.* FROM v_state_events s
 WHERE s.id = (SELECT max(x.id) FROM v_state_events x WHERE x.subject = s.subject AND x.subject_agent IS s.subject_agent);

PRAGMA user_version = 2;
