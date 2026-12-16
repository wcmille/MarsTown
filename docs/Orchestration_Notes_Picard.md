# Picard notes

1. Agents do not ask the developer questions. When many agents run (for example several `/speckit-specify`), tell each to leave its questions in the spec as `[NEEDS CLARIFICATION]` or in its report. Collect them in `docs/Orchestration_Question_Queue_Picard.md` with a recommendation for each, and send the developer one batch of five at a time. Do not send the next batch until they answer.

2. Agents started with worktree isolation branch from `main`, not from the orchestrator branch. While the specs exist only on the orchestrator branch, run planning agents in the orchestrator worktree, one folder each, and tell them not to use git write commands; Picard commits.

3. Standing rules from the developer (2026-12-16): accept agents' recommendations without asking unless the choice is a technology choice, a download or another tough decision. I may mark a spec Planned on my own if I have checked it for scope creep; record each as a commander decision. Build in the order in `specs/roadmap.md`, one Hodor per spec, until there is an MVP (specs 001 to 006).

4. Before Hodor builds new UI, the developer must approve a mockup (Hodor's rule). The colony scene mockup (artifact `673f657b-2c6e-4fde-9dde-768cda8f1fea`) is approved only "as a start" and its building heights do not yet equal task counts. Detail mockups still to make: building stages, agents asleep and at work, the colony desk. Spec 004 also needs the developer's approval to download MonoGame (not in the local NuGet cache; name exact packages, source and size first).

5. When a Hodor needs a spec checked for scope creep, use three or four read-only reviewers by folder, then apply the removals with one editing agent per folder group. Moved-to-plan items go in each spec's `checklists/requirements.md` Notes.
