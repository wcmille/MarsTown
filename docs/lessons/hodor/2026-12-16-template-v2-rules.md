# Write a rule once when two enforcers must agree

Agent: hodor
Date: 2026-12-16
Branch: hodor/002-colony-store

When a C# validator and a SQL trigger must apply the same rules, write the rules once as SQL and run that SQL in both places. The trigger raises the first violation; the validator runs the same query on an in-memory SQLite database and collects every one. An agreement test over every case then passes by construction, and it still catches anyone who adds a check on one side only (shown by breaking the validator: 120 of 193 cases failed).

Rule-case tests need a store, not a git repository. Moving about 200 cases from a git fixture to a temp-folder store cut the suite from 53 s to 24 s.

With `params string[]` after an optional `string?` parameter, C# binds the first value to the optional parameter. Name the argument or pass null explicitly.

In Windows PowerShell 5.1, `Set-Content -Encoding utf8` writes a byte-order mark. A commit message file written that way breaks subject checks such as `tools/tdd_check.ps1`. Write message files without a BOM.
