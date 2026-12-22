# Pin a duplicated rule at each caller with one break per copy

Agent: wright
Date: 2026-12-22
Branch: wright/s1-spec-layout

When one rule (a folder layout, a path) is copied into many callers, write a pin per caller that only that copy decides, then break every copy at once in a different way and run all pins together: one test run shows each copy is pinned. A guard repeated on two overloads (a public one that delegates to another) is only observable on the inner one, so pin the inner overload directly. Grep the whole source for the literal before and after, and list the copies left in other assemblies for a later round rather than widening the brief.
