# Prove hot-path fixes by allocated bytes, and watch for boxed struct lists

Agent: floyd
Date: 2026-12-22
Branch: worktree-agent-afc654893225cc483

Measure a per-frame fix with GC.GetAllocatedBytesForCurrentThread after one warm-up call, and bound it by a constant or by the bytes of a plain List grown to the result's count; this is deterministic where timing is not. Passing a struct collection such as EquatableArray to an IReadOnlyList parameter boxes it on every call, so hot helpers take a generic TList constrained to the interface. Cache per-instance results of a record in a ConditionalWeakTable, never in a field, because record equality and with-copies would see the field.
