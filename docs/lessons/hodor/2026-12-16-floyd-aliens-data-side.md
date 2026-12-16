# Check the store's limits when a producer records more, and make deliberate breaks change the outcome

Agent: hodor
Date: 2026-12-16
Branch: hodor/009-floyd-and-aliens

When a change widens what a producer records (008's test run now records every red test, not only tracked ones), check every field limit the store enforces on the new values: test names over 256 characters would have made the store reject the whole event and stop Start new day, so they are left out and the list is capped under the 64 KiB report limit, with a real-store test of the largest event. A deliberate break must change what the test sees: replacing a missing game run with the last row still passed, because that row's id equaled the alien's; give the substitute an id no alien can reach. In PowerShell, `R` is the alias of Invoke-History, so a helper named `R` silently does nothing, and checked-out files have CRLF endings, so `.Replace` with an LF here-string finds nothing; edit with the Edit tool. When a task and a contract disagree (the reader swallows store errors, but a task expected the contributor-failed warning), follow the contract and reword the task in the same commit.
