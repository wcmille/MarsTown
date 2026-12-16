# Check where a contributor's field can sit before promising it "at all times"

Agent: hodor
Date: 2026-12-16
Branch: hodor/014-remaining-workplaces

003's `ColonyExtensions.SetPlaceField` drops a field silently when the place is not in `places`, and 003 lists a workplace only while an agent stands there; so a spec line like "findings show at his place at all times" cannot be met by a contributor alone. Check the place listing rule in T001 and raise it as a decision, with a test that pins today's behavior. When an interface has no room for a contract value (a static `IBeaconKind.Label` versus "Xavier: 2"), a default interface member that returns the old value keeps every built kind byte-identical and is the smallest edit in the owning project; test it there first. Tests that assert on a missing object with `x!["key"]` go red with a NullReferenceException, which reads like a crash: use `Assert.IsAssignableFrom<JsonNode>(x)` or `?.` so the red message says what is wrong.
