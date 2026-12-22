# Two tables that call the same methods are not one table until most rows sit on both sides

Agent: wright
Date: 2026-12-22
Branch: wright/a-desk-deeds

Before merging two dispatch tables, list every deed and mark which side has it. Here only 3 of 7 desk deeds were on both the panel (item ref, commander, no reason, dialog) and the CLI act (JSON fields, any actor, reason, confirmed flag); a shared entry would hold two binders, so the same two lines move into one place and a new one-sided deed still needs one side. The real owner of each rule was already the `DeskActions` method and the `DeskPermissions` name. Look for the repeated shape inside the owner instead (here: store the report, map a first-wins refusal, give Done with the event id), and pin each copy's store-refusal text first, since a store refusal is rarely tested.
