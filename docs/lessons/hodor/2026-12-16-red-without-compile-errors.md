# Get a real red by stubbing the surface first

Agent: hodor
Date: 2026-12-16
Branch: hodor/001-documentation-trees

tdd_check rejects "a missing member" as a red reason, so write the test together with a compiling stub (a default return or NotImplementedException) and record the assertion failure it gives. For code written before its test, pin it instead: write the test, break the code on purpose, see the test fail, revert. When a generator scans "every folder" of a shared directory such as `docs/`, check what else lives there first; `docs/lessons` would have been mirrored had the tree list not been fixed.
