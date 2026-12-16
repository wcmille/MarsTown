# Build the store port on a fake first, then pin the real adapter with the same scenarios

Agent: hodor
Date: 2026-12-16
Branch: hodor/003-colony-model

Building 003's store features on an in-memory fake behind `IStoreReader` and `IStoreWriter` let the scenario files settle before 002's store existed. The real adapter was then proved by running the same scenario files in a "real store" mode (`fixture.store = "real"`), so it needed no new expectations. When the owning feature later adds the real view (002's `v_subject_state`), switch to it test-first: a stopgap reader (here, a scan of the history) can quietly differ from the store's own rules (template version, case of names).
