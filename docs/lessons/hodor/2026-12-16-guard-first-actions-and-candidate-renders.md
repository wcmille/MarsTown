# Build the guard before the actions, and render candidates by unskipping on purpose

Agent: hodor
Date: 2026-12-16
Branch: hodor/006-colony-center-desk

Building a refusal path for every action before any action exists (each allowed path throwing "built by Txxx") gave each later phase a clean red: the new scenarios failed only where the allowed path was missing, and the refusal cases already passed. Reusing the other feature's refusal service for the refused branch (rather than writing a second refusal record) kept one permission table and one refusal shape.

To make golden candidates without treating them as references, remove the `Skip` from their tests on a copy, run them so they fail and write `.actual.png`, copy those into `Golden/candidates/`, then restore the file from the copy. Look at each image before committing: a black overlay with alpha lightened the whole screen in 004's renderer, so a dialog shade was dropped rather than shipped.

Re-read another feature's code after each merge before reporting a finding against it: a mismatch seen early (the ticker reading `id` where history rows carry `event_id`) had been fixed by the time of the report.
