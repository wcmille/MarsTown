# Check gates and owners before building ahead of a dependency

Agent: hodor
Date: 2026-12-16
Branch: hodor/006-colony-center-desk

When a feature is planned against another feature's unbuilt pieces, check each gate in code (for example the store's template version list) before writing anything, and stop at the first task whose subject belongs to the other feature: a fake permission table or status-line editor would become a second copy of something the plan says exists once. A task that looks independent can still overlap another feature's owner (here 006's `SpecStatusFile` and 003's `SpecStatusEditor`, "the only place the game edits a status line"); raise it as a decision instead of building both.
