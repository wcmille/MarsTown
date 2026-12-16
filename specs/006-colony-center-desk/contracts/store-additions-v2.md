# Contract: store additions (template version 2)

Proposal P1; applies to the 002 store. Additive: v1 reports and rows keep working.

- `template_versions` gets row 2. Kinds `answer`, `decision_request`, `decision`, `decision_acted` are accepted only with `template_version` 2.
- Detail rules and field names: see [data-model.md](../data-model.md). A missing required detail key rejects the report naming the key.
- Actor rules are not enforced by the store (002 A5); the permission table of 003 does that.
- Triggers (BEFORE INSERT): `answer` whose `question_id` is not a `question` event, or is already answered, aborts "already handled". `decision` for approve or reject whose `request_id` is not a `decision_request` or already has an approve or reject aborts "already handled". `decision_acted` whose `decision_id` is not an actionable decision, or is already acted on, aborts "already handled".
- Views: `v_open_questions`, `v_pending_decisions`, `v_decisions`, `v_pending_actions` (see data-model.md).
- `marstown query --view open-questions | pending-decisions | decisions | pending-actions` returns rows as for the other views. `marstown --help` and `docs/colony-report-template.md` list the new kinds (002 SC-006).
