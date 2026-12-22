# Check that every switch arm is pinned before moving it into polymorphism

Agent: wright
Date: 2026-12-22
Branch: wright/b2-beacon-actions

Before replacing a verb switch with declarations on each type, list the arms and find the test that records each one; a default arm (here defer) is the one most often left unpinned. Write a theory with one case per verb that checks the recorded outcome, break the default arm on purpose to see it fail, then refactor. When a file you may not edit calls the switched method by name, keep that signature and let it ask the types, so the change stays inside the brief.
