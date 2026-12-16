# Contract: store additions (template version 2)

Replaced by the one consolidated v2: [../../002-colony-store/contracts/template-v2.md](../../002-colony-store/contracts/template-v2.md). This feature no longer defines its own v2 and builds none of it (002's block "Template v2 (after T036)" does).

What this feature uses from it:

- Kinds `answer` (4.5), `decision_request` (4.6), `decision_acted` (4.7) and the `decision` shape 2 with `choice` (4.10); `question` (a desk question has no `detail.request`, 4.4).
- Views `v_open_questions`, `v_pending_decisions`, `v_decisions`, `v_pending_actions` and `marstown query --view open-questions | pending-decisions | decisions | pending-actions` (section 7).
- First recorded wins ("already handled") for `answer`, approve or reject, and `decision_acted` (done by the store triggers).
- Agent names: the developer's events are written with actor `commander`, agent `Commander` (section 5).
- Desk refusals are written by feature 003 as `decision` shape 1 (`detail.refused`).
