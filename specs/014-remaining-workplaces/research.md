# Research: Remaining Workplaces

Proposals for the developer are marked P; open decisions are D and are collected at the end.

## R0 Audit against what is built (2026-12-16)

Read-only check of `src/` and `tests/` at the merge of 012, plus `docs/Agent_Workplaces.md`, `docs/colony-report-template.md`, `docs/mockups/` and `docs/style-guide/`. Status: BUILT, PARTLY, NOT BUILT.

| 014 asks for | Status | Evidence |
|---|---|---|
| Place types `audit-office`, `review-office`, `architecture-place` in the registry | BUILT (003) | `src/MarsTown.Colony/Registry/PlaceTypes.cs` (constants and `All`); `tests/MarsTown.Colony.Tests/Unit/RegistryTests.cs` (names, and `places` JSON lists `audit-office`) |
| Scrooge, Xavier, Wright workplaces | BUILT (docs) | `docs/Agent_Workplaces.md`: `scrooge: audit-office`, `xavier: review-office`, `wright: farm, architecture-place` (the file says the last two scrooge/xavier lines are an assumption from 014) |
| `Workplace:` with several types, report names one | BUILT (003, 005) | `AgentFileReaderTests`, `AgentWorkplacesTests`, `WorkplaceLineTests`, `us2-wright.scenario.json`, `ArrivalScenarios` (Wright at `architecture-place`) |
| Agent stands at the place while the report is current; expiry walk home and sleep | BUILT (005) | `PresenceRules` (`Place`, `Expired`), `ColonyPlaceDirectory.Resolve` (any registry type except `house` is a place with id = type), `ArrivalScenarios`, `TickerLinesTests` |
| Report naming a type not listed: agent at house, warning | BUILT (003, 005) | `PlaceResolver` warning `place-type-not-listed`; `PresenceRules.NotInWorkplaceList`; `Us2PlacesTests` |
| Unknown `Workplace:` type: house, no error, listed as data | BUILT (003) | `ColonyDeriver` warning `workplace-unknown-type`; `ColonyPlaceDirectory` returns null outside the registry |
| Wright at the farm whenever he works (developer decision) | PARTLY (003, 005, 008) | `farm` in the registry; `FarmLayer`, `SceneBuilder.Farm.cs`; no scenario names Wright at `farm` yet; `Agent_Workplaces.md` lists two types, so a report naming none leaves him at his house; the scene draws any agent at `farm` at his house, and gives several Wrights no squares (R13) |
| Store kinds `suggestion`, `finding`, `resolved` with rules, docs and views behavior | BUILT (002) | `DetailRules.cs`, `ReportTemplate.cs` (`NonPresenceKinds` has `resolved`), `schema.sql` triggers and views, `Harness/V2Cases.cs`, `TemplateV2/RecordKindTests.cs`, `DocumentationV2Tests.cs`, `docs/colony-report-template.md`; 002 tasks T037-T057 all ticked |
| Open items (suggestion or finding with no later `resolved`) read from events | NOT BUILT | no reader: `IStoreReader` has no such method and no view exists; `DeskActions` reads history through `ColonyStore.History` (the way to read them) |
| Xavier beacons at the colony center | NOT BUILT | `DeskBeacons.Default()` registers `draft-spec`, `question`, `merge` only; `DeskPanel` draws any other kind as a square with the kind name (`ShortLabels` lacks the new kinds) |
| Scrooge findings on his place; beacon only when `needs_decision` | NOT BUILT | `ColonyExtensions.SetPlaceField` exists (003 hook) but nothing sets `findings`; scene does not read `places` |
| Contributor registered in the game | NOT BUILT | `FolderSource` registers `PresenceContributor` and `AlienContributor` only; Carol's is owed (010 T044) |
| The three places drawn on the map | NOT BUILT | `Layout.cs` has no slot; `SceneBuilder` draws no object for them; `SceneBuilder.Presence.cs` leaves an agent at any non-building place (the farm, the three) at its house |
| Labels, shapes, golden image | NOT BUILT | no `docs/style-guide` text for them; `trash-area` is likewise not drawn yet (010) |
| Mockup | NOT BUILT | the approved boards `Main.dc.html` and `colony.png` show Scrooge, Xavier and Wright only as houses and as "Wright away"; no board shows an audit office, a review office, an architecture place, a findings tag or a Xavier or Scrooge beacon; `Desk.dc.html` shows only the diamond, circle and hexagon beacons |
| Doc test that the kinds are documented (old T006) | BUILT (002) | `DocumentationV2Tests` |

Dropped as work: the whole old Phase 2 (T003 to T006 gate and store tests), the registry entries (T010), the "mismatch and unknown type" code fixes (feature 5 owns them), the old `WorkplaceTypes.cs` and `PlaceFindings.cs` file names in `MarsTown.Colony` and the `MarsTown.Game/Drawing/WorkplaceShapes.cs` path (there is no `Drawing` folder; drawing lives in `MarsTown.Scene`).

## R1 Place type names and buildings (D1)
- **Decision**: `audit-office` (Scrooge) and `review-office` (Xavier), built in the registry, two separate buildings. `architecture-place` is also built in the registry but, since the developer decided Wright is at the farm whenever he works (2026-12-16), it has no agent that needs it: see D11 and R13.
- **Alternatives**: Scrooge and Xavier sharing one building (would need 005's same-building rule, which exists). Keep separate unless the developer says otherwise (D1).

## R2 Map position (D2)
- **Decision**: the exact tiles come from the new mockup. Constraints, from the built layout (`Layout.cs`, `docs/style-guide/map.md`), in Watney coordinates (data core (0, 0); the old numbers had every ty 6 less): buildings start at (3, 6) with pitch 3 and grow down; the house row is at ty 0 from tx 0; the farm is up and left of the buildings (near edge tx -2, ty 4 to 8, growing toward smaller tx); alien sites are at tx 15, ty 6 + 5k. The old proposal ("a workplace row south of the colony center, architecture office beside the farm") predates this layout. The tiles for the two offices come from the mockup, amended 2026-12-16 to Watney coordinates (data core (0, 0)): audit office (0, 2), review office (4, 2), each 2 by 2 (old origin (0, -4) and (4, -4); first proposal (8, -4) and (12, -4)). They overlap nothing (moved again 2026-12-16 to (4, 2) and (8, 2) by the developer, with the colony center at (0, 2); see the History), and take over the tiles (4, 2) to (5, 3) that were kept free for 011, which must now name another spot (obvious candidates are not decided here); a test pins that they overlap nothing and stay clear of the 011 facility spot once 011 names it (D2).
- **Alternatives**: put the three on the house row; scatter. Decide with the mockup.
- **Built (T055, 2026-12-16)**: the amended board puts the audit office at (0, 2) and the review office at (4, 2) in Watney coordinates. The review office takes tiles (4, 2) to (5, 3), which were kept free for 011's research facility: 011 must choose another spot (recorded here for 011; its spec is Draft and not edited by this feature).

## R3 Where suggestions and findings live (was proposal P1)
- **Settled**: the three kinds are in 002's template v2, built and accepted. This feature builds no store code. The game keeps no private state.

## R4 Lifecycle of "dealt with" (D4, proposal P2)
- **Proposal P2** (unchanged): an item is open from its `suggestion` or `finding` event until a later `resolved` event with `detail.ref` equal to its `id`, same agent. The `resolved` event can come from any actor (the store enforces no permissions, 002 A5). On resolve the beacon item disappears and the item leaves Scrooge's place list in the same derivation. A `resolved` that names no open item is ignored. A repeated `id` from one agent is the same item; the first event's title stays (this is 002's contract text, section 4.8). Resolved items stay in the store history only.
- **Recommendation**: accept. Simplest, append-only, testable.
- **Open point D5**: who writes `resolved`. Today only `marstown report` can; a desk "Dismiss" button on a Xavier beacon would be a new action, new permission and new UI (mockup). Not in this feature unless the developer asks.

## R5 What a finding looks like at Scrooge's place
- **Decision** (unchanged): the place lists open findings (count and titles in the colony JSON; the drawing shows a count tag "N findings" and a mark per finding, with text and not color alone). A finding that needs a decision carries `needs_decision: true`, drawn with a "!" mark and the word "decision". The look is confirmed by the mockup (D3).

## R6 Beacons
- **Decision**: two `IBeaconKind`s in the new library, registered as 010 registers `CarolBeaconKind` (in the game's desk registry, `DeskController`): `xavier-suggestion` (items = open suggestions; label "Xavier: N") and `scrooge-finding` (items = open findings with `needs_decision`; each labeled "Scrooge: <title>"). Item titles are cut for drawing only; the JSON keeps the full text. The desk panel already draws an unknown kind as a square with a short label; whether they get their own shapes (the three built kinds have diamond, circle and hexagon) is a mockup decision (D3). Registering them in the game changes the desk picture only when an item exists, and then it needs the approved mockup (as 010 T044).
- **Name**: beacon kind names use hyphens (`draft-spec`, `carol-list`), so `xavier-suggestion` and `scrooge-finding` fit.

## R7 Presence rules, mismatch and unknown types (D6)
- **Decision**: no code here. 003 and 005 own them. Their warning codes are hyphenated: `place-type-not-listed` (a report names a type not in the agent's list) and `workplace-unknown-type` (a `Workplace:` type not in the registry). The old research text used underscores (`workplace_not_listed`, `unknown_workplace_type`); those names do not exist. Tests in this feature pin the new fixtures against the real codes.

## R8 Two agents at one place (D5)
- **Decision**: no rule here. 005's rule applies.

## R9 Drawing and golden image
- **Decision**: extend `MarsTown.Scene` (as 012 and 009 did), not a new drawing layer: a `SceneBuilder.Workplaces.cs` beside `SceneBuilder.Aliens.cs`, a `Layout` slot per place, the colony reader learns `places[].findings` (one more field on the view, as 009 added aliens). Shapes: audit office a rectangle, review office a hexagon, architecture office a trapezoid, each with its text label, as the old plan said; the mockup may change them. The figure of an agent at the place is drawn by extending `PresenceFigure` and the walk ends, as 009 T031 did for the alien site. Golden images are produced by `SceneImage` into `tests/MarsTown.Game.Tests/Golden/candidates/` with the test skipped until the developer approves each image individually (004, 008, 009, 012 rule).
- **Draw rule (FR-010)**: a place is drawn only when a known agent lists its type in `workplace_types`. Drawing all three always would change every approved golden image of the scene (as moving the data core did, 004). With the rule, only fixtures that already have Wright (`presence.json` has him with `architecture-place`) or Scrooge or Xavier change, and each such image goes to candidates for approval (D8).
- **Alternatives**: always draw (cleaner map, but redraws and re-approval of about every golden image); sprites (012's sprite path, later).

## R10 Report text is data
- **Decision**: titles and messages are rendered as text only, never parsed, evaluated or used as paths (`BitmapFont` draws characters only; the desk does the same for questions).

## R11 Where the code goes (D7)
- **Decision**: a new headless library `MarsTown.Workplaces` (`OpenItems`, `WorkplaceContributor`, the two beacon kinds) with `MarsTown.Workplaces.Tests`, referencing `MarsTown.Store`, `MarsTown.Colony` and `MarsTown.Desk` (for `IBeaconKind`), as `MarsTown.Carol` does. Never Scene, Game or Farm. Everything drawn goes into the existing `MarsTown.Scene` and `MarsTown.Game`. No package is added.
- **Alternatives**: put the open-item reader and the kinds into `MarsTown.Desk` (no new project, but Desk would then own the `places[].findings` contributor, which is not a desk concern), or into `MarsTown.Colony` (Colony would need the store's history API; 003 uses a narrow read port, `IStoreReader`). A new project is cheap here and follows 009 and 010.

## R12 Reading events
- **Decision**: read through `ColonyStore.History(new HistoryFilter { Kind = ... })`, as `DeskActions` and `AlienContributor` do (check `StoreEventReader` in `MarsTown.Aliens`, T001), and reuse its pattern rather than adding a method to 003's `IStoreReader`. If T001 finds that a port is needed, add the smallest member and report it.

## Decisions for the developer

| ID | Decision | Recommendation |
|---|---|---|
| D1 | Scrooge and Xavier in separate buildings (spec assumption) or one shared building | Separate |
| D2 | Tile slots of the three places (mockup) and the clear gap for 011's facility | Per the mockup; test pins no overlap |
| D3 | The new mockup: the three places, the findings tag, the beacon shapes (own shapes or the fallback square), Wright and the others at the places | Approve a new board before T021 |
| D4 | Lifecycle of "dealt with" (R4) | Accept P2 |
| D5 | Whether the desk gets a "Dismiss" action to write `resolved` | No, later; `marstown report` for now |
| D6 | Warning codes (R7) | Keep 003's hyphenated codes |
| D7 | New library `MarsTown.Workplaces` (R11) | Accept |
| D8 | Draw a place only when an agent lists its type (R9) | Accept; candidates for the few fixtures that change |
| D9 | Who makes Xavier and Scrooge emit `suggestion` and `finding` (their `.claude/agents/` definitions, which agents may not edit) | The developer edits them, or says to leave it; the data side works without it |
| D10 | `docs/Agent_Workplaces.md` calls scrooge and xavier lines "an assumption from spec 014" | Confirm the lines, then the sentence is reworded (T036) |

## R13 Wright at the farm, several Wrights on different farm tiles (developer decisions 2026-12-16; D11, D12)

- **Decided by the developer**: Wright is at the farm whenever he is working (refactors and surveys alike). If more than one Wright is working, all are at the farm, each on a different square, told apart by worktree as several Hodors and Floyds are.
- **How the built code places several agents today**: presence gives one row per agent per worktree path, ordered by agent then worktree path (ordinal), and a label `Wright (<branch>)` when an agent has more than one row (`PresenceCalculator.Snapshot`, `Labeled`). The scene draws one figure per row. Several Hodors at one building all stand on the same spot (`BuildingSpot`) with the row label under each, so they overlap. Each Floyd stands at his own alien site, found by his row's worktree path (`SiteEnd`, 009 T031, T052). The farm has no spot for agents: `FarmObject` draws the plots across the whole 4 x 4 tile square (the plots fill the unit square, `FarmDrawList`), and an agent at the place `farm` is drawn at his house (`SceneBuilder.Presence.cs`, the fallback when a place is neither a building nor a site).
- **Squares (replaced 2026-12-16)**: the first design put Wrights on a four-tile apron outside the near edge with a cap of 4 and a "+N more Wrights" chip. The developer replaced it: "Wright doesn't need special squares. Any square on the farm is fine." Now: A Wright figure stands on a farm tile, on the plots themselves (no special squares; developer decision 2026-12-16). The farm tiles are taken in a fixed order: by ty ascending, and within a row by tx descending, starting at the tile (FarmTile.X + FarmSize - 1, FarmTile.Y). The k-th Wright row at the farm, in ordinal order of `worktree_path` (a row with no path first), takes the k-th tile of that order, and when there are more Wright rows than tiles the order starts again (k modulo the tile count), so two figures then share a tile and both labels draw. There is no cap and no chip. The slot depends only on the sorted rows, so it is the same at every redraw and for any arrival order; a row that ends moves the later ones up one tile, which is the rule, not flicker.
- **Drawn size, so the plot stays readable**: a figure is the standard placeholder figure (about 12 by 28 px with its shadow, on a 64 by 32 px tile) with no tooltip box over it; it is drawn after the farm's own primitives, never changes them, and the plots keep their color and coverage picture around it. The figure is at the tile's center, so at most one tile of the plot picture is partly covered per Wright. A scene test pins that the farm's primitives with Wrights equal those without. If the developer finds a figure hides a plot, the fixed order can skip tiles that carry text marks; not needed now.
- **Farm growth (developer decision 2026-12-16)**: the farm may grow down and left (toward larger ty) as well as up and left (toward smaller tx), up to the same down-and-left distance as the buildings. The Wright rule uses the farm's own tile list (`Layout.FarmTile`, `Layout.FarmSize`), so it needs no change when the farm is enlarged; only the tile order's start tile moves with the farm's corner. What would change in 008 is listed in `docs/style-guide/map.md` and spec 008 (`Layout.FarmTile`/`FarmSize` and the farm golden image).
- **Who counts**: any presence row of an agent whose name is `Wright`, whose place (or walk end) is `farm` and whose state is working or waiting or walking to or from it. An agent other than Wright whose entry lists `farm` would use the same apron (the rule is "a row at the farm", not a name); today only Wright lists it.
- **Colony JSON**: nothing new. Each Wright's row already carries `worktree_path`, `branch`, `place` `farm` and the label (005). The slot is derived in the scene from those rows. A scenario with two Wrights in two worktrees pins the rows and their order (T008).
- **Mockup**: needed, because Wright figures on the farm are new UI. The approved farm board and `farm.png` show the farm without agents; `Main.dc.html` shows only "Wright · away" at his house. The new board must show one Wright, three Wrights and five Wrights on different farm tiles, walking in and out, with labels (D3, D12, D13).
- **Fixed by the decision**: `docs/Agent_Workplaces.md` has `wright: farm, architecture-place`. A Wright report naming no place type then gives the note "several workplace types; the report names none" and leaves him at his house, so the decision needs `wright: farm` (single type, so a report with no place type puts him at the farm) or a change to the report convention. This is the developer's choice (D11); the file is a doc, not an agent definition.
- **If `architecture-place` is dropped**: remove it from `PlaceTypes`, the `RegistryTests` and the scenarios that name it (`us2-wright.scenario.json`, `us2-places.scenario.json`, `ReservedNamesTests`, `Us2PlacesTests`, presence `Fakes.cs`, `presence.json`) and 002's contract text; those are built features' files, so it is a separate change the developer approves. If it is kept it stays an unused registry entry, or gets a role the developer names.

## R14 Scrooge at the building of the feature he audits (developer decision 2026-12-16)

- **Decided by the developer**: "Scrooge can go to an office if there is nowhere else to go, but generally Scrooge is going to be auditing documents that are associated with a feature, and he should just go to that building's location on the map." So Scrooge's place is the building of the feature his report names, as Hodor's is; the audit office is the fallback.
- **How Hodor's place resolves today** (read, not changed): 003 `PlaceResolver.PlaceFor` returns `construction-site:<feature id>` for a feature found by folder name or number (`FindFeature`, `SpecReader.Names`), and the warning `place-feature-missing` with the house for a feature with no spec. 005 `ColonyPlaceDirectory.Resolve(type, feature)` gives `PlaceRef(type, "construction-site:<id>", IsBuilding: true)` for a feature with a spec, and a generic spot (`IsGeneric`, note "no spec for X") for none, and `PresenceRules.Place` builds the row from it. The scene (`SceneBuilder.Presence.cs`) recognizes a figure at `construction-site:<id>` by the prefix and stands it at `BuildingSpot`, with the walk ends the same, so a Scrooge row at that place id needs no scene change to be drawn at the building.
- **Decision (D14)**: no new registry type. Scrooge's entry stays `scrooge: audit-office` (`docs/Agent_Workplaces.md` stays right: the first place is where he stands when he works with no feature to go to). The two resolvers learn one rule for the type `audit-office`: with a feature that has a spec, the place is the feature's building (id `construction-site:<id>`, `IsBuilding`, type reported as `audit-office`); with no feature, the place is `audit-office`; with a feature that has no spec, the place is `audit-office` with the warning `place-feature-missing` (003, data only) and the note "no building for <feature>" in the presence row (005, fixed text plus the matched feature name as Hodor's "no spec for"). A `place_type` naming `audit-office` in the report behaves the same; a report naming another listed type is unchanged. The edit is small and lands in two built projects (003 and 005), like T006; tests first.
- **Alternatives**: a new registry type `feature-building` that Scrooge lists first and `audit-office` second (the type list is the wrong place for a rule that depends on the report's feature, and it would change 003's registry tests and the colony JSON `workplace_types`); drawing Scrooge at a spot beside the building (a second kind of spot with no gain).
- **Inside the building**: 005 sets `inside_building` (the roof cut away) for an agent working at a building. For Scrooge at a building the same rule applies (one rule, no exception). That is a guess the developer may reverse (mockup G11): Scrooge could stand beside the building instead.
- **Both agents at one building**: Hodor building and Scrooge auditing the same feature is the usual case; 005's overlap rule applies (both figures and labels draw).
- **Findings**: a finding belongs to the place of the feature in its own report (the common field `feature` of the event, template v1), the building when it has one, else the audit office. `OpenItem` gets a `Feature` (string or null, as reported). `WorkplaceContributor` writes `places[].findings` for each place that has any (`ColonyExtensions.SetPlaceField(place, "findings", ...)`; the place must exist in `ColonyContext.Colony`, else the finding goes to `audit-office`). The finding entry in the JSON keeps `id`, `title`, `needs_decision`. The scene reads `places[].findings` of every place and draws the findings tag on the place that lists them. A `resolved` ends the item wherever it is listed (R4).
- **Several features across worktrees**: presence already gives one row per agent per worktree path, labeled `Scrooge (<branch>)` when more than one; each row resolves its own feature; a test with two worktrees and two features pins it (T049).
- **Beacon**: unchanged; only findings with `needs_decision` beacon, wherever they are listed. The item's `subject` may carry the feature id (the desk shows the finding; the developer sees which feature).
- **Mockup**: the board shows Scrooge at a feature building with the findings tag on it as the main case and the audit office as the fallback case, labeled so (panels 2c and 3).


## Decisions added by the re-check (2026-12-16)

| ID | Decision | Recommendation |
|---|---|---|
| D11 | Is `architecture-place` still needed (nothing in the spec uses it now that Wright works at the farm)? Options: (a) remove it from the registry and from `Workplace` entries; (b) keep it as a registry type that nobody uses yet; (c) give it a job the developer names. And change `docs/Agent_Workplaces.md` to `wright: farm`? | (a) in a separate approved change, and `wright: farm`; until decided nothing here draws or tests it beyond the built tests |
| D12 | Wrights stand on any farm tile, drawn on the plots, in the fixed tile order of R13 (replaces the apron squares, cap and chip) | Accept; draw it in the new mockup |
| D13 | Wright figures at the farm: the mockup must show 1, 3 and 5 Wrights on different farm tiles | Include in the D3 board |
| D14 | Scrooge stands at the building of the feature his report names; the audit office is the fallback; no new registry type; `scrooge: audit-office` stays (R14) | Decided by the developer (2026-12-16); recorded here |
| D15 | Should Xavier also go to the building of the feature he reviews (his review office stays as specified until the developer says)? | Ask; no change meanwhile |
| D16 | Scrooge at a building: roof cut away (`inside_building`, one rule with Hodor) or standing beside it (mockup G11)? | Same as Hodor; the developer may reverse |
| D17 | The farm may grow down and left (larger ty) as well as up and left, up to the same down-and-left distance as the buildings (decided 2026-12-16; style guide "Growth directions"). Wrights stand on any farm tile (R13), so nothing here changes when it grows | Decided; see the note in R13 |

## Decisions added by the build (2026-12-16)

| ID | Decision | Recommendation |
|---|---|---|
| D18 | FR-006 says Scrooge's findings show at his place at all times, but 003 lists the audit office in `places` only while an agent is there, and a contributor cannot add a place; so `places[].findings` shows only while Scrooge's report is current (pinned by `WorkplaceColonyTests.D14_...`). Options: (a) 003 lists a workplace place whenever a known agent lists its type (matches D8's draw rule; changes 003 scenario expectations such as `RegistryTests` and `us2-places`, so it is a change to a built feature); (b) put the list under a top-level key instead (contract change); (c) accept: the findings show while Scrooge works, and decision findings stay on the desk beacon always | (a), with the drawing tasks, since the scene needs the same rule |

## R15 Findings and suggestions as beacons over the offices (developer decision 2026-12-16)
- **Decided**: Xavier's suggestions float over the review office; Scrooge "also has an office, that's where his findings should go"; clicking a beacon starts the action; the desk goes (spec 006 R13). "ALL Scrooge findings go there now": the per-building tag and the routing by feature (R14's Findings paragraph, T052, T054) are superseded. R14's place rule for Scrooge himself (he stands at the feature building) stands.
- **Why `places[].findings` stays at the audit office**: the office's tooltip lists its findings (T039), and the list text can read the feature from it. The beacon items come from 006's `DeskView`, not from this key.
- **Alternative**: drop `places[].findings` altogether. Rejected for now: built tests and the tooltip use it; removing it is a later cleanup.
- **Counts**: with only some findings needing a decision (US2 sc.4 before), the beacon now counts all open findings; the list marks decision ones.
- **D18 closed**: the audit office need not be in `places` for the beacon; an undrawn office makes the beacon fall back to Watney's data core (006 D3).

## Decisions added by the amendment (2026-12-16)

| ID | Decision | Recommendation |
|---|---|---|
| D19 | Scrooge's beacon counts all open findings (not only needs_decision) | Yes, the developer said all findings go to his office |
| D20 | Draft spec, question and merge beacons stay at Watney's data core and are 006's | Yes |
| D21 | Drop the findings tag on buildings and the audit office, nothing replaces it | Yes; the list and the beacon carry the count |
