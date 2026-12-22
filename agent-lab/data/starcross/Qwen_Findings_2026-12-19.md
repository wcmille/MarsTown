# Qwen findings

Reports from a local model (Qwen Bug Hunt, Starcross tools/qwen-hunt.ps1, now agent-lab qwen-hunt.ps1; moved from Starcross docs/ on 2026-12-21). None is true until reproduced. Set each Status to confirmed, false or fixed.

## src/Starcross.App.Core/ShellViewModel.cs lines 1-300

Checked: src/Starcross.App.Core/ShellViewModel.cs lines 1-300 @ c564e1a10d9bddca92237718a39a672c4c7eea00
2026-12-19 06:15, qwen3.8:27b, commit 5d6274ec, 2.3 min, 1 reported

### Q-1

Status: unchecked

```text
METHOD: ShellViewModel
LINE: `() => _workspace.Edits is not null ? Options() : new PipelineOptions { UserDataDirectory = ResolveUserDataDirectory() },`
INPUT: Asteroid detection is enabled in the settings card (`Asteroid.Settings.Enabled == true`). A project is opened (`ProjectWorkspace.Show` sets `View`, and `Edits` is null until the edit session is created). The step board re-resolves the cards in this state ΓÇö e.g. via `StepBoard.RefreshExport` ΓåÆ `ShowStates` ΓåÆ `Resolve`, which only bails out when there is no project.
EXPECTED: The board resolves with the project's options, where `Asteroid` comes from the user's live settings (`ProjectWorkspace.Options()` uses `Asteroid = asteroid()` ΓåÆ `Asteroid.Settings`), so an enabled detection step is not put in the "off" set.
ACTUAL: With `Edits == null` the closure returns `new PipelineOptions { UserDataDirectory = ... }`, whose `Asteroid` is `AsteroidDetectionSettings.Default` ("off by default", PipelineOptions.cs:36). `StepBoard.Resolve` (StepBoard.cs:108ΓÇô111) sees `Enabled == false` and adds `StepId.Asteroid` to `off`, so the Asteroid card is shown as turned off even though the user enabled detection. The same fallback also drops the user's Gradient/Denoise/Sharpen/Wavelet settings (so `off` wrongly gains `StepId.Refine` when the user has one of them on) and the project's stretch settings that the real `Options()` carries.
```

## src/Starcross.App.Core/ShellViewModel.cs lines 301-600

Checked: src/Starcross.App.Core/ShellViewModel.cs lines 301-600 @ c564e1a10d9bddca92237718a39a672c4c7eea00
2026-12-19 06:18, qwen3.8:27b, commit 5d6274ec, 3.5 min, 1 reported

### Q-2

Status: unchecked

```text
METHOD: SavePatterns
LINE:         return saved;
INPUT: A project whose saved paths are not accepted (the case `UnacceptedPathsException` exists for), with a repaired Bayer pattern to save (MosaicRepairCoordinator calls SavePatterns): `SetMosaicOverrides` throws `UnacceptedPathsException`, `PathQuestions.SaveAsking` catches it and queues the path question via `AskLater`, and the user then answers that question "save with these paths anyway" (QuestionAnswer.Primary).
EXPECTED: The caller learns the outcome after the save has actually happened, so when the user accepts the path question and the save completes, the result reported is "saved".
ACTUAL: `SavePatterns` returns `saved == false` immediately, before the user has even been asked; the deferred `AskThenAsync` only sets `saved = true` later, after the accepted project has been stored and `SetMosaicOverrides` run again, so the caller's decision and message are made against "not saved" while the save then succeeds (and on cancel the same bool reads "not saved"), leaving the returned result out of step with the project's actual state.
```

## src/Starcross.App.Core/ShellViewModel.cs lines 601-900

Checked: src/Starcross.App.Core/ShellViewModel.cs lines 601-900 @ c564e1a10d9bddca92237718a39a672c4c7eea00
2026-12-19 06:26, qwen3.8:27b, commit 5d6274ec, 7.5 min, 1 reported

### Q-3

Status: unchecked

```text
METHOD: Reveal
LINE:             RevealRow(target.Subject);
INPUT: A project on the Project step with two similar folders: `D:\astro\lights`, whose only light was deleted (so it lists no frames, and the message "file D:\astro\lights\b.fits is missing" names that folder as a subject), and sibling folder `D:\astro\lights2`, which holds `a.fits`. The user triggers the message's reveal action.
EXPECTED: The explorer selects a row belonging to the folder the message is about, `D:\astro\lights`.
ACTUAL: `RevealRow` (ProjectExplorerViewModel.cs:84) builds its candidate rows with a raw prefix test, `Subject.File(p).Value.StartsWith(subject.Value, StringComparison.OrdinalIgnoreCase)`, with no directory-separator boundary. `D:\astro\lights2\a.fits` starts with `D:\astro\lights`, so it is the only candidate, and `ProjectTreeViewModel.Reveal` returns the first match: the explorer selects and brings into view `a.fits` in the unrelated folder `lights2`. (The codebase guards against exactly this in SnapshotPresenter.cs:44 ΓÇö "the path of one folder can start the path of another" ΓÇö but not here.)
```

## src/Starcross.App.Core/ShellViewModel.cs lines 901-928

Checked: src/Starcross.App.Core/ShellViewModel.cs lines 901-928 @ c564e1a10d9bddca92237718a39a672c4c7eea00
2026-12-19 06:28, qwen3.8:27b, commit 5d6274ec, 1.6 min, 1 reported

### Q-4

Status: unchecked

```text
METHOD: SetProjectStepDownloading
LINE: projectStep.IsDownloading = downloading;
INPUT: A project whose Project step is Failed with a current error (e.g. an earlier external-file download failed with a drive-offline or unreadable-file message for StepId.Project, so the card shows a failure tooltip), then the user starts downloading an external file again, which calls SetProjectStepDownloading(true)
EXPECTED: The card switches to the "Downloading" state and every value derived from that state refreshes, including the card's tooltip (the view binds ToolTipService.ToolTip to StateTip, and StateTip is null while IsDownloading is true because IsFailed becomes false)
ACTUAL: The StepItem.IsDownloading setter (StepItem.cs:94-109) raises IsFailed, StateWord, IconGlyph and the other state flags but not StateTip, even though StateTip depends on IsDownloading via IsFailed (StepItem.cs:165, 218) ΓÇö unlike the State setter and Mark, both of which do raise StateTip ΓÇö so the card shows "Downloading" while its tooltip still displays the previous failure text; conversely, when the download finishes and SetProjectStepDownloading(false) is posted with State still Failed, IsFailed flips back to true but the tooltip is left cleared and never re-raises the failure text until some other change happens to fire it
```

## src/Starcross.App/Views/MainWindow.xaml.cs lines 1-300

Not checked, to be tried again: 2026-12-19 06:37, qwen3.8:27b, commit 5d6274ec, 9.5 min

```text
API Error: Claude's response exceeded the 128000 output token maximum. To configure this behavior, set the CLAUDE_CODE_MAX_OUTPUT_TOKENS environment variable.
```

## src/Starcross.App/Views/MainWindow.xaml.cs lines 301-600

Checked: src/Starcross.App/Views/MainWindow.xaml.cs lines 301-600 @ e14718ae72a3d72b2484670c8705e88e043e57f3
2026-12-19 06:40, qwen3.8:27b, commit 5d6274ec, 2.5 min, 0 reported

## src/Starcross.App/Views/MainWindow.xaml.cs lines 601-900

Checked: src/Starcross.App/Views/MainWindow.xaml.cs lines 601-900 @ e14718ae72a3d72b2484670c8705e88e043e57f3
2026-12-19 06:44, qwen3.8:27b, commit 5d6274ec, 4.3 min, 1 reported

### Q-5

Status: unchecked

```text
METHOD: CreateProject
LINE:             () => ViewModel.Messages.All[^1].Message.Cause);
INPUT: a session whose message panel already holds a message from an earlier action (for example, the warning added when opening a project is refused because a run is active); then, with no run active, start a new project on a folder whose files cannot be added, and when the app asks what to do with the project file, answer No
EXPECTED: the New Project dialog to reopen with the reason this creation failed (NewProjectFlow only calls failureCause when create() returns Failed, and expects that failure to have reported itself)
ACTUAL: the answer-No branch of Open returns ProjectCreation.Failed without adding a message (ProjectSessionController.cs line 540; every other Failed branch there reports first, e.g. lines 547 and 564), so Messages.All[^1] is the earlier unrelated message and the dialog reopens blaming this creation's failure on it; in a fresh session with an empty message panel the same expression is [^1] on an empty list and throws IndexOutOfRangeException, crashing the app instead of reopening the dialog
```

## src/Starcross.App/Views/MainWindow.xaml.cs lines 901-964

Checked: src/Starcross.App/Views/MainWindow.xaml.cs lines 901-964 @ e14718ae72a3d72b2484670c8705e88e043e57f3
2026-12-19 06:47, qwen3.8:27b, commit 5d6274ec, 2.8 min, 1 reported

### Q-6

Status: unchecked

```text
METHOD: Execute
LINE: await OpenProject();
INPUT: a stacking run is in progress (so `IsRunning` is true and `CanOpen` is false), and the user presses the Ctrl+O shortcut
EXPECTED: the open is refused, as with every other entry point while a run is active: the File > Open menu item is disabled by `CanOpen` (MainWindow.xaml line 23), `NewProject()` returns early when `!ViewModel.CanOpen` (lines 599ΓÇô602), and recent-project menu items are disabled (RecentProjectsMenu.cs line 45); `ShellViewModel.CanOpen` is documented "Another project may be opened only when nothing is being processed"
ACTUAL: `ShortcutTable.RouteOf` maps OpenProject to `CommandRoute.OpenProject` regardless of the run's state (ShortcutTable.cs lines 84ΓÇô90), the keyboard accelerator stays enabled while running (nothing in the `CanOpen` property-changed handler at lines 232ΓÇô238 disables it), and `OpenProject()` (lines 561ΓÇô570) contains no `CanOpen` check ΓÇö so the file picker opens, and picking a project file calls `ViewModel.Session.OpenAsync(file.Path)` while the run is still in progress
```

## src/Starcross.App.Core/Labels.cs lines 1-300

Checked: src/Starcross.App.Core/Labels.cs lines 1-300 @ 74b293cdbd7809a37ed75084bebfb8a42ae2b039
2026-12-19 06:51, qwen3.8:27b, commit 5d6274ec, 3.5 min, 0 reported

## src/Starcross.App.Core/Labels.cs lines 301-600

Checked: src/Starcross.App.Core/Labels.cs lines 301-600 @ 74b293cdbd7809a37ed75084bebfb8a42ae2b039
2026-12-19 06:53, qwen3.8:27b, commit 5d6274ec, 2 min, 0 reported

## src/Starcross.App.Core/Labels.cs lines 601-900

Checked: src/Starcross.App.Core/Labels.cs lines 601-900 @ 74b293cdbd7809a37ed75084bebfb8a42ae2b039
2026-12-19 06:54, qwen3.8:27b, commit 5d6274ec, 0.9 min, 0 reported

## src/Starcross.App.Core/Labels.cs lines 901-1187

Checked: src/Starcross.App.Core/Labels.cs lines 901-1187 @ 74b293cdbd7809a37ed75084bebfb8a42ae2b039
2026-12-19 06:55, qwen3.8:27b, commit 5d6274ec, 1.4 min, 0 reported

## src/Starcross.Pipeline/PipelineRunner.cs lines 1-300

Checked: src/Starcross.Pipeline/PipelineRunner.cs lines 1-300 @ def39328803b4f3ed968e9a221f4fcea0d02c3ba
2026-12-19 07:01, qwen3.8:27b, commit 5d6274ec, 6.3 min, 3 reported

### Q-7

Status: unchecked

```text
METHOD: Run
LINE:             return Refused(marks.Problem);
INPUT: A project whose lights are a/l1.fits, b/l1.fits, c/r1.fits, d/r1.fits (two same-named pairs); options with Reference = "r1" and Quality.Keep = ["l1"]; then PipelineRunner.Run(project, backend, options).
EXPECTED: The refusal report (State = Refused) should carry the run's already-collected warning that the keep mark "l1" matched two lights and applies to all of them (in Report.Warnings / Report.Notices), as this same method's PlanOnly path (lines 124-129) and canceled path (lines 132-138) do from the same warnings list.
ACTUAL: LightMarks.Resolve returns the mark warning in ResolvedMarks.Warnings together with the reference Problem, but line 90 returns Refused(marks.Problem), and the Refused helper (lines 59-60) always builds the report with Warnings = [] and Notices = [], so the recorded warning about the keep mark is dropped from the returned report; only the reference problem appears, in Message.
```

### Q-8

Status: unchecked

```text
METHOD: Plan
LINE:     public static RunPlan Plan(Project project, PipelineOptions? options = null) => RunPlanner.Plan(project, options);
INPUT: A project with lights a/l1.fits and b/l1.fits; options with Reference = "l1". Call PipelineRunner.Plan(project, options), then PipelineRunner.Run(project, backend, options).
EXPECTED: Plan's docstring says it reports "What Run(...) would do", so it should agree with Run that the run cannot proceed on the ambiguous reference (for example, throwing the ArgumentException its docstring documents for options that are not valid).
ACTUAL: RunPlanner.Plan (RunPlanner.cs line 29) takes only LightMarks.Resolve(project, lights, options).Options and discards .Problem and .Warnings, so Plan returns an ordinary RunPlan with the stages planned to run or be reused, for options that Run refuses with 'The reference light "l1" matches 2 lights; name one of: ...'.
```

### Q-9

Status: unchecked

```text
METHOD: Run
LINE:             return Refused(
INPUT: A project that would be refused for not enough disk, but with just enough space that the disk check passes; StartFrom = "stack"; no saved stack result (so an earlier stage's ResultState is Missing).
EXPECTED: The refusal report should include the disk space estimate the run just computed (Report.DiskSpace), as the not-enough-disk refusal on line 172 of this same method does.
ACTUAL: CheckReadinessAndDisk computed and returned the estimate (line 103, the disk element of the tuple), but the refusal at lines 111-113 is built with the Refused helper, which never sets DiskSpace, so Report.DiskSpace is null on this refusal while the not-enough-disk refusal of the same project includes it.
```

## src/Starcross.Pipeline/PipelineRunner.cs lines 301-600

Not checked, to be tried again: 2026-12-19 07:14, qwen3.8:27b, commit 5d6274ec, 12.4 min

```text
API Error: 500 no user query found in messages. This is a server-side issue, usually temporary ΓÇö try again in a moment. If it persists, check your inference gateway (localhost:11434).
```

## src/Starcross.Pipeline/PipelineRunner.cs lines 601-900

Checked: src/Starcross.Pipeline/PipelineRunner.cs lines 601-900 @ def39328803b4f3ed968e9a221f4fcea0d02c3ba
2026-12-19 07:25, qwen3.8:27b, commit 5d6274ec, 10.5 min, 1 reported

### Q-10

Status: unchecked

```text
METHOD: RunBatchStage (and RunBatchQuality, via RecordFailed/RecordCanceled)
LINE: `if (accum[i].Batches > 0 && !run.Outcomes.Exists(o => o.Stage == name))`
INPUT: A project with 6 lights on a card that fits 2 lights per batch, so 3 batches; calibrate, cosmetic, debayer and align all need to run. Batches 1ΓÇô2 finish for every stage (4 lights aligned and kept on disk). In batch 3 the align stage throws (e.g. the GPU is lost mid-run), so `RunBatchStage` returns false and the run stops.
EXPECTED: The report should count the lights align had already processed before it stopped (4), the same way the other pre-align stages in the same report carry their per-batch accumulated `LightsHandled`, and consistent with the run's own "finished results are kept" message.
ACTUAL: `RecordStoppedPreAlignStages` skips the stopping stage because it already has a Failed/Canceled outcome, so align's accumulated `Handled`/`Refused`/`Duration` in its `StageBatchAccumulator` (4 lights over 2 batches) are discarded and its outcome is recorded with `LightsHandled = 0, LightsRefused = 0`; the 4 kept aligned lights are never counted, while calibrate/cosmetic/debayer in the same report show their accumulated counts.

I could not demonstrate a second bug with a concrete input, so I'm reporting only the one above.
```

## src/Starcross.Pipeline/PipelineRunner.cs lines 901-1071

Not checked, to be tried again: 2026-12-19 07:35, qwen3.8:27b, commit 5d6274ec, 10.8 min

```text
API Error: 500 no user query found in messages. This is a server-side issue, usually temporary ΓÇö try again in a moment. If it persists, check your inference gateway (localhost:11434).
```

## src/Starcross.App.Core/Theme/ViewRules.cs

Checked: src/Starcross.App.Core/Theme/ViewRules.cs @ 62fbf285b1dbe235f7cb3d44ce5597a05cab08e4
2026-12-19 07:41, qwen3.8:27b, commit 5d6274ec, 5.9 min, 2 reported

### Q-11

Status: unchecked

```text
METHOD: Drag
LINE:         return Math.Floor(Math.Clamp(safeWanted, Math.Min(Minimum(side), most), most));
INPUT: Window width 600 (Room = 600/2 ΓêÆ 32 = 268), saved StepListWidth = 220, PanelWidth = 340 (the WindowLayout defaults). SizePanels shows the pair proportionally: steps = 105, panel = 162. The user grabs the steps grip and drags it left to make the steps sidebar narrower, requesting e.g. 50: Drag(Sidebar.Steps, 50, 162, 600).
EXPECTED: Shrinking a sidebar can never violate the class's own contract ("leave the image area at least half the window"): 50 + 162 = 212 Γëñ 268, so the column should move to the requested width (at worst clamped to a small lower bound, as Drag's own `Math.Max(1, ...)` floor for the limit shows sub-minimum widths are contemplated) and never move against the drag.
ACTUAL: most = Math.Max(1, 268 ΓêÆ 162) = 106, which is below MinimumSteps = 180, so the lower bound `Math.Min(Minimum(side), most)` collapses to 106 ΓÇö the same value as the upper bound. Clamp(50, 106, 106) returns 106: the column, which showed 105 before the drag, snaps to 106, i.e. wider, against a leftward drag. In any window where Room < 460 (width < 984) both sidebars' legal drag range collapses to the single point [most, most]: no drag in either direction can change the width, and every shrink request snaps the column up by ~1 px.
```

### Q-12

Status: unchecked

```text
METHOD: Widths
LINE:             var fromSteps = excess * (steps - MinimumSteps) / spare;
INPUT: Window width 1200 (Room = 568), saved StepListWidth = 400, PanelWidth = 400 (a pair that fits in a window ΓëÑ 1864, e.g. set earlier at 2000), PanelClosed = true. Widths shows steps = 250 (panel closed). Dragging the steps sidebar, OtherWidth counts the closed panel at its shown width 317 ("A closed right sidebar still counts for the left grip, so that reopening changes no width"), so the user legally sets steps to 200 (200 + 317 = 517 Γëñ 568). With stores {200, 400} ΓÇö PanelWidth 400 is stale, it has not been displayable since the window shrank to 1200. The user reopens the panel; the next SizePanels runs Widths(1200, {200, 400}).
EXPECTED: Per OtherWidth's documented edge case, the width the user set (200) should be preserved and the panel should reopen at the 317 that counted during the drag; the pair 200 + 317 fits in Room, so nothing needs to give.
ACTUAL: Widths budgets the saved pair (200 + 400 = 600 > 568, excess 32) and splits it over both sidebars: steps = 200 ΓêÆ 4.6 = 195, panel = 400 ΓêÆ 27.4 = 372. The width the user just set shrinks from 200 to 195, and the panel reopens at 372 instead of the 317 that counted ΓÇö With leaves the stale other-side width unchanged and Widths then enforces it against the width the user most recently chose.
```

## src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs lines 1-300

Checked: src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs lines 1-300 @ 7465594ca5b253fbd53227011725b712f8ad378d
2026-12-19 07:46, qwen3.8:27b, commit 5d6274ec, 4.8 min, 2 reported

### Q-13

Status: unchecked

```text
METHOD: ReuseExistingDetectionsAsync
LINE: await PersistSightingsAsync(catalog, held, alignedFrames, referenceWcs, cancellationToken).ConfigureAwait(false);
INPUT: Run the pipeline with asteroid detection enabled and a frame catalog configured, but no star catalog imported: detection succeeds, the plate solve fails (NoCatalogReason), and the manifest is saved with HasWcs=false and pixel-only candidates. Then import a star catalog and re-run the pipeline on the same frames. Reuse now passes (same settings and fingerprints, and CanReuse's HasWcs check sees "no WCS" on both sides), so line 139 solves the WCS successfully and saves the manifest with sky coordinates (line 143), and the candidates are identified/confirmed.
EXPECTED: The catalog is written as the fresh path does it (lines 108-121, which keeps the solved WCS from WithSkySolutionAndWcs and passes it to PersistSightingsAsync at line 121): confirmed asteroid appearances plus the major planets of every frame, with catalog frame rows stored at their true dimensions and camera/telescope/filter metadata.
ACTUAL: Line 157 passes the referenceWcs parameter ΓÇö which is null, since the pipeline always calls this stage with referenceWcs: null ΓÇö instead of the WCS that was just solved two lines above and discarded by the WithSkySolution wrapper (line 285). PersistSightingsAsync therefore hits `if (wcs is null) return;` (line 342) after writing the candidate appearances: no planets are recorded for any frame, and the catalog frame rows are upserted as 1x1 with null camera, telescope, filter and mosaic (EnsureCatalogFrameAsync, lines 395-410). Whether planets end up in the catalog depends on whether this run happened to be a fresh run or a reuse of the same inputs.
```

### Q-14

Status: unchecked

```text
METHOD: RunIfEnabledAsync
LINE: .OrderBy(f => f.Metadata.ObservationDate ?? DateTimeOffset.MinValue)
INPUT: Three aligned frames whose exposure times differ enough that start-time order and midpoint order disagree: frame A with DATE-OBS 2026-12-18T22:00:00Z and EXPTIME 300 (midpoint 22:05:00Z), frame B with DATE-OBS 2026-12-18T22:02:00Z and EXPTIME 60 (midpoint 22:03:00Z), frame C with DATE-OBS 22:30:00Z. Run detection once, then re-run the pipeline on the same frames.
EXPECTED: The second run reuses the stored manifest, since the set of input frames is unchanged (fingerprint strings are built the same way on both sides: path plus midpoint with the :O format).
ACTUAL: The stage orders the fingerprints by ObservationDate (lines 80-84), giving [A, B, C], while the detector stores InputFrameFingerprints in exposure-midpoint order via FrameTimeOrderer (AsteroidDetector.cs:44, DetectionRun.cs:52), giving [B, A, C]. AsteroidManifestStore.CanReuse compares the two lists with the order-sensitive SequenceEqual (AsteroidManifestStore.cs:86), so reuse is refused and the full asteroid detection re-runs on every pipeline run for this project, and the stage check keeps reporting that aligned lights need detection.
```

## src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs lines 301-600

Checked: src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs lines 301-600 @ 7465594ca5b253fbd53227011725b712f8ad378d
2026-12-19 07:52, qwen3.8:27b, commit 5d6274ec, 5.6 min, 3 reported

### Q-15

Status: unchecked

```text
METHOD: Check
LINE: .OrderBy(x => x.Meta?.ObservationDate ?? DateTimeOffset.MinValue)
INPUT: Three aligned lights in one project, including a.fits (DATE-OBS 2026-12-01T22:00:00Z, 120 s exposure) and b.fits (DATE-OBS 2026-12-01T22:01:00Z, 10 s exposure). Asteroid detection runs successfully once and saves its manifest. Re-run the pipeline with the same lights and settings.
EXPECTED: The stored detections are for exactly the same set of frames, so CanReuse should match the fingerprints and the stage should report "asteroid detections are current" with LightAction.Reuse and not re-run detection.
ACTUAL: The detector stores InputFrameFingerprints in exposure-midpoint order (b at 22:01:05 before a at 22:02:00, via FrameTimeOrderer), but Check builds the current list ordered by observation start (a before b), and AsteroidManifestStore.CanReuse compares with SequenceEqual, which is order-sensitive. The lists never agree, so Check reports LightAction.Run ("aligned lights need asteroid detection") and the full detection re-runs on every pipeline run, even though nothing changed.
```

### Q-16

Status: unchecked

```text
METHOD: PreserveReviewStatuses
LINE: var priorById = existing.Candidates.ToDictionary(c => c.Id, StringComparer.Ordinal);
INPUT: A manifest in the working folder whose Candidates array contains two candidate objects with the same "Id" value (hand edit; AsteroidManifestStore.Load only checks the candidates are non-null and accepts it). Then the pipeline runs asteroid detection for this project.
EXPECTED: Per Load's contract, a manifest that is invalid or "made by other rules" is treated as absent so detection runs again; the run should succeed with fresh detections.
ACTUAL: ToDictionary throws ArgumentException (an item with the same key has already been added) inside PreserveReviewStatuses, and the exception propagates unhandled out of RunIfEnabledAsync, so the stage crashes instead of re-running detection.
```

### Q-17

Status: unchecked

```text
METHOD: EnsureCatalogFrameAsync
LINE: var cachedId = await catalog.TryGetFrameIdByPathAsync(framePath, fileSize, cancellationToken).ConfigureAwait(false);
INPUT: A light a.tif (byte size 1,048,576) is already in the catalog (a FrameLocation row and a Frame record whose ObservationDate is 2026-06-01). The observer retakes the field with identical camera settings, the pipeline overwrites a.tif in place with different pixels but the same byte size, and the asteroid stage then persists sightings for it.
EXPECTED: The new content gets a fresh identity ΓÇö the content hash FrameFingerprint.ComputeSha256(framePath) exists for exactly this case ΓÇö and the new detections and planet positions are linked to a frame record with the new observation date.
ACTUAL: TryGetFrameIdByPathAsync matches on (RelativePath, ByteSize) only and returns the old FrameId, so the content hash is never computed and the stale Frame record is reused; the new detections and the planet positions computed at the new date are stored against the old frame row.
```

## src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs lines 601-774

Checked: src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs lines 601-774 @ 7465594ca5b253fbd53227011725b712f8ad378d
2026-12-19 08:00, qwen3.8:27b, commit 5d6274ec, 7.9 min, 2 reported

### Q-18

Status: unchecked

```text
METHOD: ReadAlignedInput
LINE: ? new AlignedFrameInput(path, metadata, () => ReadAlignedPixels(context, path, coveragePath, cancellationToken))
INPUT: An aligned frame the align stage kept only on the GPU card: CardStore (writesNoFiles) stored its channels+coverage in the resident channel pool (ResidentStackPool ledger) and its metadata in the resident frame pool (ResidentFramePool._metadata), then deleted both the .fits and the .cov file (CardStore.cs lines 32-33). The channel pool is later released by ReleaseAllResident() (ResidentHandoff.Release, Stacker, or BeginNormalize), while the frame pool still holds the metadata entry (only ReleaseAllResidentFrames clears it). Then the asteroid stage runs for that frame.
EXPECTED: The stage should fail cleanly for that frame with a reason (as the stack stage does: "the aligned image does not exist ΓÇö run alignment first"), since the frame's only copy is gone; it should not route to a file the pipeline deliberately deleted.
ACTUAL: ReadAlignedMetadata still finds the metadata (line 737), so ReadAlignedInput takes the lazy route; TryReadResidentAlignedPixels then fails the channel read (line 700) and gives up; there is no held/scratch copy; the file route at line 682 calls ImageFileReader.Read on the deleted file and throws ImageFileException ("The file cannot be read..."), which propagates out of RunIfEnabledAsync and fails the run ΓÇö the metadata pool and the pixel pool are checked independently, so "metadata exists" is mistaken for "frame readable".
```

### Q-19

Status: unchecked

```text
METHOD: ReadAlignedPixels
LINE: return new AlignedPixels(ImageFileReader.Read(path, asSource: false), ReadCoverageFile(context, coveragePath, cancellationToken));
INPUT: An aligned frame whose metadata (held in the resident frame pool, returned by ReadAlignedMetadata at line 737 and stored in AlignedFrameInput at line 650) declares HasFullCoverage = true ΓÇö the FR-063 case, "alignment verified 100% valid pixel coverage so external .cov reads may be skipped" ΓÇö so no .cov file was written for it. The channel pool has been released, so the pixel read falls through to the file route, and the frame's .fits file exists on disk.
EXPECTED: The frame is served from disk with Coverage = null, exactly as the memory routes do with the same metadata: line 668, line 678 and line 710 all compute hmCoverage ?? (imgMeta.HasFullCoverage ? null : ReadCoverageFile(...)), and the test ReadAlignedInput_FullCoverageMetadata_SkipsMissingCoverageFileRead asserts a full-coverage frame with a missing .cov file reads fine.
ACTUAL: The file route at line 682 reads the coverage file unconditionally without ever looking at the frame's HasFullCoverage flag, so ImageFileReader.Read throws on the missing .cov file and the stage dies ΓÇö the same frame that lines 668/678/710 would have returned with Coverage = null.
```

## src/Starcross.Asteroid/Detection/AsteroidDetector.cs

Checked: src/Starcross.Asteroid/Detection/AsteroidDetector.cs @ 103c4b9fff0563b3b5b9cf56a5a42be1ee44462e
2026-12-19 08:03, qwen3.8:27b, commit 5d6274ec, 3.1 min, 0 reported

## src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 1-300

Checked: src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 1-300 @ 7c6a78247753829c22705c2eb4d017994c4f953b
2026-12-19 08:07, qwen3.8:27b, commit 5d6274ec, 3.8 min, 1 reported

### Q-20

Status: unchecked

```text
METHOD: AutoAddIndexedCalibrationAsync
LINE: `            .Select(f => f.Frame)`
INPUT: Project contains light `D:\Observing\M42\M42_001.fit` whose header records no camera (catalog row Camera = null, Telescope = "80ED"); a dark `D:\Observing\Calib\dark_30s.fit` not yet in the project has the same size/binning and header camera "ZWO". A managed folder `Optics_80ED_ZWO` (optics.json Camera=ZWO, Telescope=80ED) exists in the user data directory. User adds the M42 folder: the guard flow asks the optics question (CatalogSyncService.cs:215-221) and the user picks `Optics_80ED_ZWO`, so a correction `light.Camera = "ZWO"` is saved to catalog.db (CatalogSyncService.cs:220 via OpticsGap.SaveAsync). Immediately after, `AutoAddIndexedCalibrationAsync` runs (ProjectSessionController.cs:247) with this same `FolderIndexResult`.
EXPECTED: the matching dark is auto-added to the project ΓÇö the app just learned the light's camera is "ZWO" (persisted correction, catalog.db) and the dark's recorded camera is "ZWO", so the two frames match.
ACTUAL: `lightSamples` is built from the raw in-memory indexed frames (`f.Frame`, line 251) with the saved correction never applied ΓÇö unlike `AskForMissingOpticsAsync`, which explicitly calls `store.ApplyToFrameAsync` (CatalogSyncService.cs:205) because indexed frames are raw. The matching then compares the uncorrected light against the catalog row: `OptionalEquals(null, "ZWO")` returns false (FolderIndexer.cs:400-408, null on one side and a value on the other never matches), so `FindMatchingCalibrationAsync` rejects the dark and it is not added, even though the user answered the optics question two seconds earlier and both sides of the comparison are known to be "ZWO".
```

## src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 301-600

Checked: src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 301-600 @ 7c6a78247753829c22705c2eb4d017994c4f953b
2026-12-19 08:12, qwen3.8:27b, commit 5d6274ec, 5.1 min, 3 reported

### Q-21

Status: unchecked

```text
METHOD: ResolveLocationState
LINE: return FolderPaths.IsInside(userData, filePath)
INPUT: User data directory is C:\Users\wayne\StarcrossData; the app restarts, so the in-memory _locationCache is empty; a frame E:\shots\m13\a.fits (E: removable) was previously mirrored to C:\Users\wayne\StarcrossData\Optics_T_S\Lights\P1\2026_12_18\a.fits, so the catalog holds both a local and an external location for it; ResolveLocationState(@"E:\shots\m13\a.fits") is called (e.g. by the tree via ShellViewModel, or by EnsureActiveExternalFilesLocalAsync at line 680)
EXPECTED: FrameLocationState.BothLocalAndExternal ΓÇö the state ComputeLocationState produces for these locations (line 1079), and the value the cache held before the restart, so the file is shown as having a local copy and not treated as an external-only candidate
ACTUAL: FrameLocationState.ExternalOnly ΓÇö the fallback classifies purely by whether the path string is inside the user data directory and ignores the cataloged local location, so the same file reports ExternalOnly after a restart and BothLocalAndExternal after indexing/refreshing; EnsureActiveExternalFilesLocalAsync (line 680) therefore puts an already-copied frame back into the external-only list and re-runs the copy pipeline for it
```

### Q-22

Status: unchecked

```text
METHOD: ResolveLocationState
LINE: ? FrameLocationState.LocalOnly
INPUT: User data directory is C:\Users\wayne\StarcrossData; the current working directory is C:\Users\wayne\StarcrossData\Projects\proj1; the file exists at C:\Users\wayne\StarcrossData\calib\bias01.fits; the public API is called with the relative path: ResolveLocationState(@"..\..\calib\bias01.fits")
EXPECTED: FrameLocationState.LocalOnly, because the path resolves to a file inside the user data directory
ACTUAL: FrameLocationState.ExternalOnly ΓÇö the method never calls Path.GetFullPath (unlike ResolveAndCacheLocationsAsync at line 665 and ResolveOfflineFrameIdAsync at line 913, which both normalize first), and FolderPaths.IsInside is a string prefix check that can never match a relative path against the absolute user data prefix, so a local file is classified as external and EnsureActiveExternalFilesLocalAsync (line 680) treats it as an external-only file
```

### Q-23

Status: unchecked

```text
METHOD: IndexFoldersWithCatalogAsync
LINE: foreach (var kv in labelsByFolder)
INPUT: The caller passes folderPaths ["C:\shots", "C:\shots\m13"] where C:\shots\m13 is a junction to a volume mounted as E: with the label "M13" and C: has no label; the file C:\shots\m13\a.fits is indexed, so it is inside both labeled folders
EXPECTED: The drive label to be stored for the file follows the order the caller gave the folders (the code's own rule, "the first entry stands", line 366)
ACTUAL: The label loop breaks on the first containing folder in the Dictionary's hash-based enumeration order, which is not the caller's order; when the outer C:\shots entry (label null) enumerates first, _locationCache gets a null label for a file that physically lives on the "M13" volume, and ResolveExternalDriveLabel then falls back to Path.GetPathRoot, reporting "C:\" as its drive label
```

## src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 601-900

Checked: src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 601-900 @ 7c6a78247753829c22705c2eb4d017994c4f953b
2026-12-19 08:15, qwen3.8:27b, commit 5d6274ec, 3.4 min, 2 reported

### Q-24

Status: unchecked

```text
METHOD: EnsureActiveExternalFilesLocalAsync
LINE:                 && ResolveLocationState(p) == FrameLocationState.ExternalOnly)
INPUT: Portable mode with userData = D:\Data. E:\shots\flat1.dng is cataloged and active in the project. 1) EnsureActiveExternalFilesLocalAsync runs: the file is uncached, so it passes the filter, is copied to D:\Data\shots\flat1.dng, and the copy loop stores _locationCache["E:\shots\flat1.dng"] = (BothLocalAndExternal, label). 2) D:\Data\shots\flat1.dng is deleted (user tidying the mirror, or the app's own AppDataPurger). 3) EnsureActiveExternalFilesLocalAsync runs again while E:\shots\flat1.dng still exists and E: is connected.
EXPECTED: The guard re-derives the state (as its own uncached path does via FilterAlreadyLocalInCatalogAsync ΓåÆ ComputeLocationState, which checks File.Exists of the local copy) and re-copies the file from E: into D:\Data.
ACTUAL: ResolveLocationState (line 439) returns the cached BothLocalAndExternal, which is not ExternalOnly, so the file is excluded at line 680 and never re-copied for the life of the process ΓÇö nothing ever removes entries from _locationCache, and this method's own re-resolution code is never reached for it, so the project is left pointing at a local file that no longer exists.
```

### Q-25

Status: unchecked

```text
METHOD: ResolveAndCacheLocationsAsync
LINE:                         var label = _locationCache.TryGetValue(file, out var prev) ? prev.DriveLabel : driveLabel ?? Path.GetPathRoot(file);
INPUT: D:\shot.dng is resolved while the drive at D: is labeled "STICKY" (e.g., after a download, the cache entry holds DriveLabel "STICKY"). The user swaps D: for a different physical drive labeled "BIG" containing the same file, then calls RefreshLocationsAsync(["D:\shot.dng"]).
EXPECTED: The refresh re-resolves the file's location, so the stored entry and ResolveExternalDriveLabel("D:\shot.dng") reflect the current drive: "BIG" (the label of the connected volume found at line 873).
ACTUAL: Line 894 keeps prev.DriveLabel ("STICKY") whenever the cache already has the file, while the state on the same entry is refreshed; the label is never updated, so the UI and messages keep naming a drive that is no longer connected.
```

## src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 901-1084

Checked: src/Starcross.App.Core/Catalog/CatalogSyncService.cs lines 901-1084 @ 7c6a78247753829c22705c2eb4d017994c4f953b
2026-12-19 08:18, qwen3.8:27b, commit 5d6274ec, 2.8 min, 2 reported

### Q-26

Status: unchecked

```text
METHOD: CreateDefaultCatalogMetadataReader
LINE: Offset: info.Offset is { } off ? (int)Math.Round(off) : null,
INPUT: A valid FITS light frame whose header carries a non-finite offset, e.g. `OFFSET = NaN / Offset (ADU)` (FITS permits NaN; the codebase treats this parse as able to return non-finite values ΓÇö MetadataMapper.TelemetryFromOptics nulls them via double.IsFinite)
EXPECTED: The offset is unknown, so the catalog frame gets Offset = null, consistent with FrameInfo's "Unknown values are null" and the IsFinite guard used for other header numbers
ACTUAL: Math.Round(NaN) returns NaN and the unchecked (int) cast yields int.MinValue, so the catalog stores Offset = -2147483648 (a physically impossible offset) for that frame
```

### Q-27

Status: unchecked

```text
METHOD: CreateDefaultCatalogMetadataReader
LINE: Offset: info.Offset is { } off ? (int)Math.Round(off) : null,
INPUT: A frame header with `OFFSET = 2.5` (or 0.5)
EXPECTED: Rounded as elsewhere in this codebase, where the same kind of header-to-int conversion uses MidpointRounding.AwayFromZero (MetadataMapper.cs lines 54-55), giving 3 (1)
ACTUAL: Math.Round uses its default MidpointRounding.ToEven, so the frame is indexed with Offset = 2 (0) ΓÇö a half-ADU offset is dropped instead of carried
```

## src/Starcross.App.Core/Display/ImageViewModel.cs lines 1-300

Checked: src/Starcross.App.Core/Display/ImageViewModel.cs lines 1-300 @ 84e0266e1a00f7b0ff8d08b0a0baa3fc17ad3c4e
2026-12-19 08:27, qwen3.8:27b, commit 5d6274ec, 8.9 min, 2 reported

### Q-28

Status: unchecked

```text
METHOD: FitZoom
LINE: `        ? Math.Min((double)_viewWidth / source.Rows.Width, (double)_viewHeight / source.Rows.Height)`
INPUT: Show a zero-size picture, e.g. `await image.ShowAsync(new ImageSource(new ArraySource(0, 0, new float[0]), ImageKind.Frame, false))` (an empty or zero-dimension image file), with no picture on show.
EXPECTED: The class treats a 0-size picture as "nothing to show" everywhere else (`VisibleArea` returns null when `ImageWidth < 1`, `Within` returns 0 when `size == 0`), so showing it should complete without an exception and without an infinite zoom.
ACTUAL: `(double)512 / 0` is `+Infinity`, so `FitZoom` is `+Infinity`; `Fit()` sets `Zoom = +Infinity`; `Apply()` then calls `CpuSurface.SetView(+Infinity, 0, 0)`, which throws `ArgumentOutOfRangeException` ("Zoom must be finite") out of `ShowAsync` ΓÇö after `Replace` has already disposed the old surface, set `Shown`/`Surface`/`_stretch`, and fired `ImageChanged`, leaving the view with `Zoom = +Infinity` (`ZoomText` = "Γê₧") and the failure reaching the caller only as a translated message. The same exception occurs via the other branch when a 0├ù0 picture replaces one on show (`IsSameAspect(2, 2, 0, 0)` is true, `ratio = 0`, `Zoom /= 0` ΓåÆ `+Infinity` ΓåÆ `Apply()` ΓåÆ throw).
```

### Q-29

Status: unchecked

```text
METHOD: BaseStretch
LINE: `    internal DisplayStretch? BaseStretch => _colorBalancedStretch ?? _linkedStretch;`
INPUT: 1) `await image.ShowAsync(new ImageSource(new ArraySource(2, 2, [[1f, 2f, 3f, 4f]]), ImageKind.Stack, true))` so a base stretch is resolved and stored in `_linkedStretch`/`_colorBalancedStretch`; 2) `image.Close()` (the normal "no picture for this step" path) so `Shown` is null; 3) with no picture on show, `PlaybackCoordinator.CommonStretchAsync` hits its `catch` (first playback frame cannot be read, e.g. the file was deleted) and does `return _image.BaseStretch;`.
EXPECTED: With no current picture, `BaseStretch` should be null (its doc: "The base stretch of the current picture") and `AppliedStretch` should be null (its doc: "The curve the picture on show is viewed through"), so the playback fallback would get no stretch rather than an unrelated picture's curve.
ACTUAL: `Close()` clears `_source`/`_surface` but never resets `_stretch`, `_linkedStretch`, or `_colorBalancedStretch`, so after `Close()` both `BaseStretch` and `AppliedStretch` keep returning the closed picture's stretch (and `PlaybackCoordinator` at `PlaybackCoordinator.cs:319` reads `BaseStretch` without checking `ShownPath`), so playback frames are rendered with the curve of a picture that is no longer on show, until the next `ShowAsync` overwrites it.
```

## src/Starcross.App.Core/Display/ImageViewModel.cs lines 301-600

Checked: src/Starcross.App.Core/Display/ImageViewModel.cs lines 301-600 @ 84e0266e1a00f7b0ff8d08b0a0baa3fc17ad3c4e
2026-12-19 08:36, qwen3.8:27b, commit 5d6274ec, 9.1 min, 1 reported

### Q-30

Status: unchecked

```text
METHOD: Close
LINE:         _source = null;
INPUT: 1) Show a linear stack picture with automatic color balance, so `_colorBalancedStretch`/`_linkedStretch` are set (BaseStretch is non-null). 2) Close the picture (e.g. switch to a step with no picture; `Shown` is now null). 3) In a frame step select at least two frames and make the first frame in the list unreadable (delete or corrupt its file). 4) Start playback (Play button or space).
EXPECTED: With no picture on screen the playback's common-stretch fallback is null (or derived from a readable frame), so the frames play without any stretch; `BaseStretch` is documented as the base stretch of the *current* picture, and there is none after Close.
ACTUAL: `Close` clears `_source`, `Surface` and the kept/recent lists but never resets `_stretch`, `_linkedStretch`, `_colorBalancedStretch` (only `ShowAsync` assigns them, lines 303ΓÇô306), so `BaseStretch` still returns the closed picture's stretch. `PlaybackCoordinator.CommonStretchAsync` (line 296) guards its first `BaseStretch` use with `shown is not null`, but its catch fallback (line 319) does not: reading the unreadable first frame throws `ImageFileException`, the catch returns the stale `_image.BaseStretch`, and that stretch of the closed picture is stored in `_playbackBaseStretch` and applied to every frame of the playback (`PlaybackStretch()` ΓåÆ `_cache.Open`/`SetView`).
```

## src/Starcross.App.Core/Display/ImageViewModel.cs lines 601-831

Checked: src/Starcross.App.Core/Display/ImageViewModel.cs lines 601-831 @ 84e0266e1a00f7b0ff8d08b0a0baa3fc17ad3c4e
2026-12-19 08:42, qwen3.8:27b, commit 5d6274ec, 5.5 min, 2 reported

### Q-31

Status: unchecked

```text
METHOD: PatchedRowSource.ReadRow
LINE: `_area.ReadRow(channel, y - _y, destination.Slice(_x, _area.Width));`
INPUT: A whole picture with three channels and an area with one plane, both legal for the constructor: `var whole = new PlaneRowSource(new[] { new float[8], new float[8], new float[8] }, 4, 2); var patched = new PatchedRowSource(whole, new[] { new float[4] }, 0, 0, 4, 1);` then `patched.ReadRow(1, 0, destination)` ΓÇö the reader is entitled to channel 1 because the constructor accepted the area and `patched.Channels` reports 3.
EXPECTED: Row 0 returns the area's values for its one plane and the whole picture's values elsewhere, as the class contract (its `Channels` property) promises for every row.
ACTUAL: `planes[1]` throws `IndexOutOfRangeException`, because `PatchedRowSource.Channels` is `_whole.Channels` (line 809) but `PlaneRowSource` only has one plane; the constructor validates x, y, width and height (lines 795ΓÇô798) but not that the area has at least the whole picture's channels, so a reader iterating the advertised channels crashes mid-row on the second and third channels.
```

### Q-32

Status: unchecked

```text
METHOD: PlaneRowSource.ReadRow
LINE: `public void ReadRow(int channel, int y, Span<float> destination) => planes[channel].AsSpan(y * width, width).CopyTo(destination);`
INPUT: Planes that do not cover the declared size, e.g. `new PlaneRowSource(new[] { new float[2] }, 2, 2)` followed by `ReadRow(0, 1, destination)` (row past the last the data holds), or the same with `ReadRow(1, 0, destination)` (channel past the plane list).
EXPECTED: The source refuses inconsistent planes and size in its constructor, the way `PatchedRowSource`'s constructor (lines 795ΓÇô798) refuses an area that reaches outside the picture.
ACTUAL: `PlaneRowSource` has no constructor validation at all, so `planes[channel]` throws `IndexOutOfRangeException` for an out-of-range channel and `AsSpan(y * width, width)` throws `ArgumentOutOfRangeException` for a row whose data the planes do not hold, taking down the renderer that reads the picture.
```

## src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 1-300

Checked: src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 1-300 @ c00828513e836a58018f03079d6e22537ebe78b5
2026-12-19 08:50, qwen3.8:27b, commit 5d6274ec, 7.6 min, 1 reported

### Q-33

Status: unchecked

```text
METHOD: OnSectionsChanged
LINE: if (_sections?.Step == StepId.Stretch && !EditSession.SameValues(Shown(), _requested ?? Settings))
INPUT: In the Stretch step, set Strength to 0.7 (render succeeds, picture shown). Make the stretch service fail (e.g. `FakeStretchService.Held` returns a faulted task / the real render reports a failure), then set Strength to 0.9 ΓÇö `Render()` records `_requested` = the 0.9 settings synchronously, then the draw fails, so the picture on screen is still the 0.7 one. Now leave the step (`sections.Step = StepId.Export`) and come back (`sections.Step = StepId.Stretch`).
EXPECTED: Coming back to the step shows a picture made with the current settings, so the app renders (or at least attempts to) the 0.9 settings, since the kept/last-drawn picture is of the 0.7 settings.
ACTUAL: `Render` set `_requested` before the draw succeeded and the failure never invalidates it, so `SameValues(Shown(), _requested)` is true and `OnSectionsChanged` skips the render; the step keeps showing the stale 0.7 picture with the controls at 0.9, and no render is attempted until the user changes a control again.
```

## src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 301-600

Not checked, to be tried again: 2026-12-19 08:58, qwen3.8:27b, commit 5d6274ec, 8.6 min

```text
METHOD: `StarReach` setter (`StretchStepViewModel.cs:327`); LINE: 334 ΓÇö `var reach = (int)Math.Clamp(Math.Round(value), 0, StarSettings.MaximumReach);`; INPUT: type `2.5` (or `0.5`) into the Star Reach box ΓÇö the control is an EditSlider whose NumberBox accepts decimals between its Minimum 0 and Maximum 10 (`StretchView.xaml:167`); EXPECTED: the whole-pixel value nearest to the typed one, halves carried up ΓÇö `2.5 ΓåÆ 3`, `0.5 ΓåÆ 1`; ACTUAL: `Math.Round`'s default is banker's rounding (`MidpointRounding.ToEven`), so `2.5` is stored as `2` and `0.5` as `0` (while `3.5 ΓåÆ 4`, `4.5 ΓåÆ 4`), so the setting the box then re-displays is one pixel below what was asked for, and `0.5` silently becomes a zero-reach star mask.

METHOD: `EndDrag` (`StretchStepViewModel.cs:397`); LINE: 414 ΓÇö `if (_session.History.Position != before || _session.History.CanUndo)`; INPUT: in the Stretch step of a project that has at least one edit in its history (so `History.CanUndo` is true), press a slider (e.g. Strength already at 1.0) and release without the value changing ΓÇö `EditSlider` calls `BeginDrag()`/`EndDrag()` on press/release and the clamped value is discarded by `EditSession.SetStretch` as unchanged, so no history entry is made; EXPECTED: a drag that changes nothing saves nothing ΓÇö the class's own contract ("Changes until `EndDrag` ΓÇª make one history entry and one write", line 386) and the sibling test `ADragThatChangesNothingSavesNothing` in `AsteroidMinSnrDragTests.cs:73` for the same `ISliderDragTarget` protocol; ACTUAL: because `CanUndo` is true, `Remember()` still runs and invokes the save callback ΓÇö in the app that is `SaveStretch` ΓåÆ `ProjectSessionController.SaveSettings`, which always ends in `ShellState.Save` (an unconditional file write, `ShellStateStore.cs:58`) and, for a project not yet saved to a file, can raise the save-where question ΓÇö even though no setting changed.
```

## src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 601-900

Checked: src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 601-900 @ c00828513e836a58018f03079d6e22537ebe78b5
2026-12-19 09:05, qwen3.8:27b, commit 5d6274ec, 6.8 min, 0 reported

## src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 901-1200

Checked: src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 901-1200 @ c00828513e836a58018f03079d6e22537ebe78b5
2026-12-19 09:13, qwen3.8:27b, commit 5d6274ec, 7.9 min, 1 reported

### Q-34

Status: unchecked

```text
METHOD: ResetAllGhsPasses
LINE: 1181
INPUT: GHS panel open with no saved passes. Click "Reset params" (commits GHS factor=0, intensity=0, symmetry=0, shadow=0, highlight=1 ΓÇö the same defaults ResetAll writes). Then choose the "Linear (BP / WP)" transform and drag the black point slider to 0.3 ΓÇö the picture re-renders with the 0.3 black cut. Finally click "Reset all" (GhsResetAllButton, always enabled).
EXPECTED: The picture re-renders with the black point back at 0, matching the reset controls. ResetGhsParams guarantees exactly this by ending with an explicit `_ = Render();` because, as its comment says, "The values only the view holds may be all that changed."
ACTUAL: ResetAllGhsPasses resets the view-local black point (0.3 ΓåÆ 0, slider updates), then calls `Set(Settings.With(ghsStretchFactor: 0.0, ghsB: 0.0, ghsSymmetryPoint: 0.0, ghsShadowProtection: 0.0, ghsHighlightProtection: 1.0, ghsPasses: GhsPassStack.Empty))` ΓÇö but those committed values are already 0/0/0/0/1 with empty passes, so the JSON is identical and `EditSession.SetStretch` (EditSession.cs:64) returns early: no `Changed` event, no `OnSessionChanged`, no `Render()`. `GhsZoom`/`GhsPan` are already 1.0/0.0, so no events there either. The panel shows black point 0 but the displayed picture keeps the 0.3 black cut until some unrelated change happens to trigger a render.
```

## src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 1201-1219

Checked: src/Starcross.App.Core/Editing/StretchStepViewModel.cs lines 1201-1219 @ c00828513e836a58018f03079d6e22537ebe78b5
2026-12-19 09:16, qwen3.8:27b, commit 5d6274ec, 2.8 min, 0 reported

## src/Starcross.App.Core/Editing/RefineStepViewModel.cs lines 1-300

Checked: src/Starcross.App.Core/Editing/RefineStepViewModel.cs lines 1-300 @ 0bec3e5264f690b250c66abe2214bb441d53e973
2026-12-19 09:21, qwen3.8:27b, commit 5d6274ec, 5 min, 3 reported

### Q-35

Status: unchecked

```text
METHOD: Brightness (also Color and Protection)
LINE: set => Change(BrightnessKey, Text(value), preview: true);
INPUT: With denoise.brightness saved as 0.3, set `vm.Brightness = 0.4` while subscribed to PropertyChanged (the same way the EditSlider at RefineView.xaml:80 is bound to it). The value is stored and the getter returns 0.4.
EXPECTED: PropertyChanged("Brightness") is raised, as it is for the sibling properties in the same class: `Enabled` (via `case "denoise.enabled"`, RefineStepViewModel.cs:685), `StarWidth` (line 140), `SharpenEnabled` (line 104), and `WaveletSharpenViewModel.Set` (line 89), so the bound control and any other observer see 0.4.
ACTUAL: No PropertyChanged is raised for the property that changed. The switch in `Change` (RefineStepViewModel.cs:683-697) matches `case "denoise.luminance"`, `"denoise.chroma"`, `"denoise.detailProtection"` ΓÇö three keys that exist nowhere else in the codebase; the real keys are `denoise.brightness`, `denoise.color`, `denoise.protection` (SettingCatalog.cs:313-315). So the getter returns 0.4 while every observer of "Brightness" (e.g. the EditSlider/NumberBox, whose refresh runs in `EditSlider.SyncFromExternal` only when the property notifies) still shows 0.3; a value that the setter did not store, or that was set by other code, is never reflected in the control.
```

### Q-36

Status: unchecked

```text
METHOD: Deconvolution (and Amount)
LINE: OnPropertyChanged(nameof(SharpenOptions));
INPUT: With sharpen.deconvolution saved as 0.3, set `vm.Deconvolution = 0.5` while subscribed to PropertyChanged.
EXPECTED: PropertyChanged("Deconvolution") is raised so the bound EditSlider (RefineView.xaml:15) and other subscribers learn the new value ΓÇö the pattern the neighboring `StarWidth` setter follows (RefineStepViewModel.cs:140-141 raises "StarWidth" and "SharpenOptions"), and the one `MoveSharpen` follows after Auto (lines 174-177 raise "Deconvolution", "Amount").
ACTUAL: The setter only raises "SharpenOptions" (line 115, and line 125 for Amount); `Change` has no case for "sharpen.deconvolution" or "sharpen.amount". A successful write therefore changes the getter's value without any "Deconvolution"/"Amount" notification, leaving the bound control stale when the stored value differs from what was written (rejected or remapped), while `StarWidth` in the same view snaps back to its effective value.
```

### Q-37

Status: unchecked

```text
METHOD: Move
LINE: if (_settings.Get(key) == value)
INPUT: sharpen.deconvolution is saved as "0.07" and sharpen.amount as "0.3". The user presses the Sharpen Auto button; the search finishes with best setting deconvolution = 0.07000000000000001, amount = 0.3, so `MoveSharpen` calls `Move("sharpen.enabled", ["sharpen.deconvolution", "sharpen.amount"], [0.07000000000000001, 0.3])`.
EXPECTED: The setting is already numerically at the found value, so nothing is written and the project is not saved as changed ΓÇö the tolerance the file itself applies for exactly this case in `Change`/`Same` (RefineStepViewModel.cs:650-655: "Numbers that differ only in the last bits are the same ... 0.07000000000000001 for 0.07", and `Move`'s own comment at lines 194-195: "If it is already exactly at the setting we found, it doesn't touch it (and doesn't save)").
ACTUAL: `Move` compares the stored text with `Text(value)` by exact string equality ("0.07" != "0.07000000000000001"), so it rewrites the setting to the longer spelling, returns true, `AutoSearchViewModel` records `_moved` and saves the project, and a preview is requested ΓÇö the project is marked changed even though the effective setting did not change, while the same value passed through `Change` would have been treated as no change.
```

## src/Starcross.App.Core/Editing/RefineStepViewModel.cs lines 301-600

Checked: src/Starcross.App.Core/Editing/RefineStepViewModel.cs lines 301-600 @ 0bec3e5264f690b250c66abe2214bb441d53e973
2026-12-19 09:29, qwen3.8:27b, commit 5d6274ec, 7.9 min, 3 reported

### Q-38

Status: unchecked

```text
METHOD: EndDrag
LINE: if (_image is not null)
INPUT: The step has already learned the image (a preview was made once), then: BeginDrag(); set Brightness to a new value (a preview render is under way); CancelPreview() ("Drops a preview still being made... the step is being left"); then EndDrag() when the slider is released (EditSlider.Unloaded / pointer release after the supersede)
EXPECTED: After CancelPreview has dropped the preview, EndDrag does not start a new preview; IsLive stays false and no new render is issued
ACTUAL: EndDrag only checks that the image is known, so it calls RequestPreview(), which sets IsLive = true, creates a fresh CancellationTokenSource and starts a new RunAsync render on the service, re-arming the live preview that CancelPreview just canceled
```

### Q-39

Status: unchecked

```text
METHOD: RunAsync
LINE: Keep(which, key, made);
INPUT: A preview render is under way, started from the pre-run input file; while it is still computing, a run finishes and the stages rewrite the files, so the shell calls FilesChanged() (ForgetPictures() clears the picture cache); the in-flight render then completes
EXPECTED: FilesChanged discards the saved pictures, so the next display of that view is rendered again from the new file (the non-overlapping order is what APictureMadeAgainAfterTheStageWroteAFileIsNotTakenFromTheOldOnes requires)
ACTUAL: the in-flight render calls Keep(view, key, made) after the cache was cleared, refilling it with a picture computed from the old file; flipping to the other view and back then hits Made(view, key) and shows the stale picture with no re-render
```

### Q-40

Status: unchecked

```text
METHOD: ImagePath
LINE: if (Options.IsNeeded && File.Exists(denoise))
INPUT: Denoise and wavelet sharpening are both on; a run completes (denoise file D1 and wavelet file W1 written); the user raises a wavelet strength and runs again: the wavelet stage writes a newer W2, but the denoise stage fails this time (for example a GPU error), so the old D1 from the first run is still on disk; FilesChanged() is then called
EXPECTED: the step shows the newest refined image actually written for the latest input, W2 (the last stage that ran)
ACTUAL: ImagePath checks the stages in pipeline order and returns D1 because denoise is still "needed" and the old file exists, so the step displays the run-1 denoised picture even though the wavelet output it would otherwise fall back to is newer
```

## src/Starcross.App.Core/Editing/RefineStepViewModel.cs lines 601-712

Checked: src/Starcross.App.Core/Editing/RefineStepViewModel.cs lines 601-712 @ 0bec3e5264f690b250c66abe2214bb441d53e973
2026-12-19 09:35, qwen3.8:27b, commit 5d6274ec, 5.8 min, 1 reported

### Q-41

Status: unchecked

```text
METHOD: Change
LINE: case "denoise.luminance":
INPUT: attach a PropertyChanged listener to the view model ΓÇö this is exactly what the two-way bindings do in RefineView.xaml (`Value="{x:Bind ViewModel.Refine.Brightness, Mode=TwoWay}"`, same for Color and Protection, lines 80/81/89) ΓÇö then set one of the strengths, e.g. `step.Brightness = 0.4` (or 1.5, a value the library refuses), which runs the setter at line 234 and hence `Change("denoise.brightness", ...)`.
EXPECTED: a property-changed event for "Brightness" (and likewise "Color" / "Protection"), the way the same method raises "Enabled" for the matching key `denoise.enabled` at line 685, and the way the sibling sliders raise their own events in their setters (`Deconvolution`/`Amount`, lines 115/125; wavelet sliders, WaveletSharpenViewModel.cs line 89) ΓÇö so the bound EditSlider re-reads the saved value through its `Value` DP change handler (EditSlider.xaml.cs `OnValueChanged` ΓåÆ `SyncFromExternal`).
ACTUAL: no event is ever raised. The real keys are `denoise.brightness`, `denoise.color`, `denoise.protection` (constants at lines 29ΓÇô31, catalog at SettingCatalog.cs lines 313ΓÇô315), but the switch cases say `denoise.luminance`, `denoise.chroma`, `denoise.detailProtection` ΓÇö strings that occur nowhere else in the repository ΓÇö so lines 689, 692 and 695 are dead code, and the `Brightness`/`Color`/`Protection` setters (lines 231ΓÇô247), unlike every other property in this view, never notify. A bound control therefore never re-reads the source after the value is set: e.g. after `step.Brightness = 1.5` is refused (Problem shows the reason, the saved value stays 0.7) the slider/box is left showing 1.5, out of step with the saved value.
```

## src/Starcross.App.Core/Steps/AsteroidDetectionViewModel.cs lines 1-300

Checked: src/Starcross.App.Core/Steps/AsteroidDetectionViewModel.cs lines 1-300 @ dc948883ff48439df172fd5143e25c1c0a81f659
2026-12-19 09:40, qwen3.8:27b, commit 5d6274ec, 5.2 min, 1 reported

### Q-42

Status: unchecked

```text
METHOD: Select
LINE: `_frame = added.Any(c => IsDetectedIn(c, shown)) ? shown`
INPUT: A result containing two candidates ΓÇö A, detected only in frame 0, and B, detected only in frame 5. Select A (frame goes to 0), then add B to the selection (Ctrl-click), which moves the frame to 5. Then remove B from the selection (Ctrl-click B again, leaving only A selected).
EXPECTED: After B is removed, the picture should show a frame that actually contains the now-sole selected candidate A (frame 0) ΓÇö the code's own stated intent, see `Click`'s comment "still shows a frame that has it".
ACTUAL: `added` is empty on a pure removal, so the expression falls back to `?? shown` and `_frame` is left at 5. The frame is now out of step with the selection: A is selected but not detected in frame 5, so `HasDetectionInCurrentFrame` is false and the overlay is empty even though a candidate is selected. The same out-of-step state is also produced by raising `MinSnr` so that the candidate that was pinning the current frame is filtered out while other candidates remain selected (`ApplyFilter` only resets `_frame` when the selection becomes fully empty).
```

## src/Starcross.App.Core/Steps/AsteroidDetectionViewModel.cs lines 301-600

Checked: src/Starcross.App.Core/Steps/AsteroidDetectionViewModel.cs lines 301-600 @ dc948883ff48439df172fd5143e25c1c0a81f659
2026-12-19 09:48, qwen3.8:27b, commit 5d6274ec, 8.4 min, 1 reported

### Q-43

Status: unchecked

```text
METHOD: ExportAstrometry
LINE:         _exporter.Export(_manifest with { Candidates = Exportable() }, request);
INPUT: A result (asteroids.json) with a sky solution (HasWcs = true) and a candidate whose `Detections` is empty ΓÇö a state the app treats as first-class elsewhere (the manifest built by its own test `ACandidateWithNoDetectionsCanBeSelectedAndLeavesTheFrame`, or the same manifest hand-edited so a candidate's `Detections` array is `[]`). The user selects that candidate, opens the context menu (the "Export astrometry" item is enabled, with no reason line beneath it), chooses "Export astrometry", and picks a save location.
EXPECTED: Per FR-030 the export either writes the selected candidates that are not dismissed or the menu item is unavailable and says why ΓÇö exactly as the panel already handles the sibling cases (nothing selected, all dismissed, via `ExportUnavailableReason`). A selected candidate with no detections has nothing to export, so it should be refused with a reason.
ACTUAL: `CanExport` is `HasSky && Exportable().Count > 0`, which is true (the candidate is neither dismissed nor below Minimum SNR), so the guard on line 401 passes and `AstrometryExporter.Export` is called. There the candidate is filtered out by `c.Detections.Any(d => d.RaDegrees is not null && d.DecDegrees is not null)`, leaving `selected.Count == 0`, and the exporter throws `InvalidOperationException("No eligible non-dismissed detections with WCS coordinates are available to export.")`. Nothing in the call path (`AsteroidDetectionPanel.ExportAsync`, the menu's `() => _ = export()`) catches it: no file is written, no message is shown, and the failure ends up in a discarded faulted task.
```

## src/Starcross.App.Core/Steps/AsteroidDetectionViewModel.cs lines 601-672

Checked: src/Starcross.App.Core/Steps/AsteroidDetectionViewModel.cs lines 601-672 @ dc948883ff48439df172fd5143e25c1c0a81f659
2026-12-19 09:54, qwen3.8:27b, commit 5d6274ec, 5.7 min, 0 reported

## src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 1-300

Checked: src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 1-300 @ 436f557f92948793ff585e9b3d243aae9f5aa5e5
2026-12-19 09:59, qwen3.8:27b, commit 5d6274ec, 5 min, 2 reported

### Q-44

Status: unchecked

```text
METHOD: ChooseTracks
LINE: if (track.Matches.Any(m => used.Contains((m.FrameIdx, m.PeakIdx))))
INPUT: 4 frames, MinMatchedFrames=3, MaxResidualPixels=1, MinSpeed=1, MaxSpeed=5. Bright object A (SNR 50, flux 200) at (26,8) f0, (28,9) f1, (30,10) f2, (32,11) f3; dim object B (SNR 30, flux 100) at (26,12) f0, (28,11) f1, (30,10) f2, (32,9) f3. The two trails cross at frame 2, so frame 2 contains a single shared peak P at (30,10). Both raw tracks exist: A = {A0,A1,P,A3}, B = {B0,B1,P,B3} (every seed pair on B's line collects P at distance 0, so no P-free version of B is ever produced).
EXPECTED: B's three non-conflicting matches {B0,B1,B3} satisfy every rule (3 ΓëÑ MinMatched=3, ΓëÑ ceil(0.4┬╖4) visible-frame share, steady motion within the speed bounds) and should be judged into a second candidate ΓÇö exactly what the method itself does for a track that loses matches to the FR-036 rule (lines 294ΓÇô297, JudgeRemaining re-enqueue).
ACTUAL: A is dequeued first (higher MeanSnr), claims P; when B is dequeued it is dropped whole by the Any-overlap check without the remaining matches ever being judged, so only one candidate is reported and the dimmer crossing object is lost.
```

### Q-45

Status: unchecked

```text
METHOD: ChooseTracks
LINE: .ThenBy(t => t.Matches[0].Peak.Y)
INPUT: 4 frames, MaxResidualPixels=1, MinSpeed=5, MaxSpeed=20, MinMatchedFrames=3, all peaks flux 100, size 1, elongation 1, SNR 50. Peaks: A=(10,10) f0, B=(20,10) f1, C=(30,9.4) f2, D=(40,11) f3. This yields exactly two valid tracks with 3 matches each: {A,B,C} (via pair AΓÇôB) and {A,B,D} (via pair AΓÇôD); each fits within the residual, each passes the speed, travel and 40%-share rules, both have identical Matches.Count (3), identical MeanSnr (50) and identical first match (frame 0, X=10, Y=10).
EXPECTED: Identical input yields identical output on every run, as the class documents itself to be ("Deterministic linear-trajectory tracklet linker", line 8); the fully tied pair should be broken by a value derived from the tracks' contents.
ACTUAL: The tie-break chain is exhausted by the first match, so the surviving track is whichever of the two sits earlier in the stable-sorted `ordered` list ΓÇö i.e. whichever order the Parallel.ForEach workers happened to insert them into the ConcurrentBag (thread scheduling). Which candidate the program reports ΓÇö the track ending at C or the one ending at D ΓÇö can differ between runs of the same input.
```

## src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 301-600

Checked: src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 301-600 @ 436f557f92948793ff585e9b3d243aae9f5aa5e5
2026-12-19 10:11, qwen3.8:27b, commit 5d6274ec, 12 min, 2 reported

### Q-46

Status: unchecked

```text
METHOD: Tracklets
LINE: `                            if (speed < minSpeed || speed > maxSpeed)`
INPUT: 9 frames at t = 0, 3, 6, 9, 12, 150, 153, 300, 303 minutes (so the sessions are 5 frames, 2 frames, 2 frames), default settings, one peak per frame: a mover at (100+t, 50) in px in frames 0ΓÇô4 and (400+tΓêÆ300, 50) in frames 7ΓÇô8, all SNR 20 flux 900; frame 5 peak (250, 50, Snr 20, Flux 900); frame 6 peak (251, Y = double.NaN, Snr 20, Flux 900).
EXPECTED: the pair (frame 5, frame 6) has velocity (1/3, NaN), i.e. a non-finite speed, so it must fail the speed range gate and no tracklet, track, or candidate containing it may be produced.
ACTUAL: `speed` is NaN and both `NaN < minSpeed` and `NaN > maxSpeed` are false, so the pair is not skipped (line 558; the `Math.Abs(dy) > maxTravel` check at line 550 also passes NaN). The 2-frame session uses `_minMatches = 2` (line 511), so TrackletAlong accepts it and its residual check `maxFitRes > MaxResidualPixels` (line 599) is false for NaN, giving a SessionTracklet with `Vy = NaN`. In FollowOnDistance every gate is a comparison that NaN fails to trip ΓÇö `chordSpeed < Min || chordSpeed > Max` (line 447), `distance > MaxNightOffset` (line 455), `dv > 0.5*vScale + 0.05` (line 462) ΓÇö so it returns NaN as the distance, NearestFollowing accepts it (`NaN >= nearestDistance` is false, line 423), ArcFrom links it, and JudgeArc's speed and residual gates (lines 736ΓÇô738) are likewise false for NaN. `Link` then returns a candidate with `SpeedPixelsPerMinute = NaN` and `PositionAngleDegrees = NaN`.
```

### Q-47

Status: unchecked

```text
METHOD: ArcFrom
LINE: `        return combined.Count >= context.MinMatched`
INPUT: 12 frames, 6 per night, 3 minutes apart, 1440-minute gap between nights; default settings (MinMatchedFrames = 4). A straight mover x = 100 + t, y = 200 + 0.05┬╖t (t in minutes), detected in all 12 frames, SNR 20, flux 9000 on night one and flux 900 on night two.
EXPECTED: the brightness rule (FR-017) rejects the 10├ù fainter night, so the seed's own six matches are not a multi-night arc; the only candidate for this object is its single-night track, which the linear linker already produces from the same six matches.
ACTUAL: RemoveUnlikeBrightness (line 409) drops all six night-two matches, leaving `combined` holding exactly the seed's own six matches; the count check on line 411 passes (6 ΓëÑ 4) and JudgeArc accepts it, so rawTracks gains a second Track whose match set is identical to the linear Track already produced for those same six points by TrackAlong/Judge. The two tracks have identical sort keys in ChooseTracks (same count, same mean SNR, same first match), so which one survives is decided by the enumeration order of the ConcurrentBag filled by Parallel.ForEach rather than by any program logic ΓÇö the surviving track's SpeedPixelsPerMinute and PositionAngleDegrees come from different fits (quadratic vs linear) and its ArcEval is set or not, so the reported candidate can differ between runs of the identical input (FR-010), and one of the two identical-match tracks is always discarded.
```

## src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 601-900

Checked: src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 601-900 @ 436f557f92948793ff585e9b3d243aae9f5aa5e5
2026-12-19 10:21, qwen3.8:27b, commit 5d6274ec, 9.9 min, 0 reported

## src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 901-1101

Checked: src/Starcross.Asteroid/Detection/TrackletLinker.cs lines 901-1101 @ 436f557f92948793ff585e9b3d243aae9f5aa5e5
2026-12-19 10:28, qwen3.8:27b, commit 5d6274ec, 6.5 min, 0 reported

## src/Starcross.App.Core/Projects/ProjectSessionController.cs lines 1-300

Checked: src/Starcross.App.Core/Projects/ProjectSessionController.cs lines 1-300 @ 67274a7c3c7b7ed63e6c46dd9366258d6bc12ebb
2026-12-19 10:33, qwen3.8:27b, commit 5d6274ec, 4.8 min, 1 reported

### Q-48

Status: unchecked

```text
METHOD: AddFolder
LINE: `await ChangeFoldersRecordedAsync(type, (project, _, _) => _environment.Projects.AddFolder(project, type, path), indexResult);`
INPUT: A project is open and a catalog database is configured (so the guard runs). The user adds folder `C:\session`, which contains `C:\session\Mars\` with light frames of target "Mars" and `C:\session\Jupiter\` with light frames of target "Jupiter". Because more than one target was found, the large-folder guard is shown; the user checks only "Mars" and clicks "Add selected". The guard returns `selected = ["C:\session\Mars"]` (the directory of the selected target's light files).
EXPECTED: Only the selected target's folder is added to the project ΓÇö that is what `CatalogGuardResult.Folders` ("the folders to add") means, and it is what the sibling `AddFoldersAsync(["C:\session"])` does with the identical guard result (it adds `effectiveFolders` = the guard's selection, leaving Jupiter's files out, as its test asserts).
ACTUAL: `AddFolder` checks only that the guard's selection is non-empty, then adds the original argument `path` (`C:\session`), so the entire tree is added to the project, including Jupiter's light frames that the user explicitly did not select.
```

## src/Starcross.App.Core/Projects/ProjectSessionController.cs lines 301-600

Checked: src/Starcross.App.Core/Projects/ProjectSessionController.cs lines 301-600 @ 67274a7c3c7b7ed63e6c46dd9366258d6bc12ebb
2026-12-19 10:39, qwen3.8:27b, commit 5d6274ec, 6.6 min, 2 reported

### Q-49

Status: unchecked

```text
METHOD: ChangeFolders
LINE: if (!OnlyWarningsIgnored(before, view.Project))
INPUT: A project whose stack/calibrate/align steps are all Done and whose saved `Ignored` list already contains warning (kind, file F). The user re-applies that same "ignore" command (ShellViewModel.cs:539 ΓåÆ `EditProject(p => ProjectEdits.Ignore(p, kind, [F]))` ΓåÆ `ChangeFolders`). `ProjectEdits.Ignore` (ProjectEdits.cs:212-213) computes the identical ignored set, so `ProjectService.Edit` (ProjectService.cs:106) sees `changed.Equals(record)` and makes no change to `view.Project`.
EXPECTED: A value-identical edit is a no-op everywhere else in this flow ΓÇö `ProjectService.Edit` skips the replace and `ProjectHistoryCoordinator.Record` (ProjectHistoryCoordinator.cs:41) records no undo entry ΓÇö so the step states should stay Done.
ACTUAL: `OnlyWarningsIgnored` (ProjectSessionController.cs:714-715) returns false because its `!after.Equals(before)` term is false when nothing changed, so `_board.MarkFinishedStale()` runs (StepBoard.cs:63-70) and every Done step is flipped to OutOfDate, forcing the user to redo all completed steps although the project is byte-for-byte unchanged.
```

### Q-50

Status: unchecked

```text
METHOD: SaveSettings
LINE: _environment.ShellState.Save(project, saved with { History = _workspace.Edits?.History.State ?? saved.History, SettingsImported = true });
INPUT: A project whose saved shell state has `LastStep = Stack`. The user opens it (restored at Stack via ProjectService.cs:65), navigates to the Align step (ShellViewModel.cs:647 sets `view.CurrentStep` without saving), changes one processing setting (ΓåÆ `OnSettingChanged` ΓåÆ this `SaveSettings`), then closes and reopens the project.
EXPECTED: The persisted shell state should record the step the user was on, as the sibling `Save()` does for the very same record (`Save` writes `saved with { LastStep = view.CurrentStep, ... }`, ProjectSessionController.cs:408; `ProjectService.Save` does the same at ProjectService.cs:88), so reopening should return the user to Align.
ACTUAL: `SaveSettings` reloads the saved state and writes it back with only `History` and `SettingsImported` set, leaving `LastStep` at the stale disk value (Stack); on reopen the user lands back at Stack and has lost their position on the Align step.
```

## src/Starcross.App.Core/Projects/ProjectSessionController.cs lines 601-716

Checked: src/Starcross.App.Core/Projects/ProjectSessionController.cs lines 601-716 @ 67274a7c3c7b7ed63e6c46dd9366258d6bc12ebb
2026-12-19 10:43, qwen3.8:27b, commit ed38a2bd, 4.1 min, 1 reported

### Q-51

Status: unchecked

```text
METHOD: ReleaseUnshown
LINE: _environment.Claims?.Release(project.Id);
INPUT: Show project A, then open project B (e.g. from the recent list) while its scan of many frames is slow, so that its lock on B is taken (OpenClaims.TryTake) but the open is not finished; while the first open is still scanning, open the same B file again from the recent list (the newer open takes its lock by reuse, since TryTake finds B already held and adds no new handle); the first, overtaken open then completes before the second one.
EXPECTED: The window that ends up showing B must hold B's single-window lock for as long as B is open, so a second Starcross window is refused with "The project is already open in another Starcross window" (specs/029 R3).
ACTUAL: ReleaseUnshown is called for the overtaken first open; its guard only spares the project that is currently shown (still A, since the second open has not finished), so it releases the one and only lock handle on B, which the pending second open was relying on. When the second open finishes, _workspace.Show displays B without the window holding B's lock, and a second window can then open and edit the same project at the same time.
```

## src/Starcross.Calibration/Calibrator.cs lines 1-300

Checked: src/Starcross.Calibration/Calibrator.cs lines 1-300 @ 9734416e384138bc265706d2e34287090a1ed23d
2026-12-19 10:49, qwen3.8:27b, commit ed38a2bd, 5.8 min, 2 reported

### Q-52

Status: unchecked

```text
METHOD: TryReuseMaster
LINE: 230: `state.WarningsByType[group.Type].AddRange(entry.Warnings);`
INPUT: A project whose `calibration.json` (manifest version 1, the only version `Load` accepts) has a master entry whose `"Warnings"` (or `"Excluded"`) property is absent ΓÇö e.g. a record hand-edited to clear the old warnings, or written by an earlier build before that property existed (the model itself documents fields as "absent in older records" for `Gain`). The master's file still exists and its inputs/settings are unchanged, so it qualifies for reuse.
EXPECTED: Per `CalibrationManifest.Load`'s own contract, a record it cannot fully use degrades gracefully: "The saved calibration record ΓÇª cannot be used (ΓÇª); everything will be rebuilt" ΓÇö or the missing list is treated as empty, as the sibling optional fields `WarningFiles`/`RepairKinds` are at lines 232 and 237 (`entry.WarningFiles ?? []`, `entry.RepairKinds ?? []`).
ACTUAL: `Load`'s validation passes (it checks the top-level lists and that each entry is non-null, but not `entry.Warnings`/`entry.Excluded`), so deserialization leaves `entry.Warnings` null. `Run` reaches `TryReuseMaster`, and `List<string>.AddRange(null)` throws `ArgumentNullException` (with only `"Excluded"` missing, line 242 `entry.Excluded.Select(...)` throws `NullReferenceException`). The exception is unhandled and propagates out of `Run` ΓÇö the calibration run crashes instead of rebuilding or replaying the master with no warnings.
```

### Q-53

Status: unchecked

```text
METHOD: BuildAndRecordMaster
LINE: 299: `.Select(w => (Warning: w, Files: state.Subjects.For(w).Where(x => x.Kind == SubjectKind.File).Select(x => x.Value).ToList()))`
INPUT: A project with two masters of the same type that both emit the identical warning text in one run (e.g. two flats sets, each producing the same checker message such as an uncovered-flat warning), about different files: master F1's warning is about `f1.fits` (folder A), master F2's about `f2.fits` (folder B). F1 is built first, then F2.
EXPECTED: Each master's saved record (`record.WarningFiles`) names only the files its own warning is about, so that later ΓÇö when F2 is replayed via `TryReuseMaster` (line 234) and shown in the report ΓÇö the warning is attributed to `f2.fits` alone.
ACTUAL: `state.Subjects` is one run-wide index and `SubjectIndex.Add` only appends (Subjects.cs:89; `For` returns everything, line 101). When F2's record is written, `state.Subjects.For(w)` already contains F1's file subject, so F2's record stores `WarningFiles = { warning: [f1.fits, f2.fits] }`. On any later run that reuses F2, `TryReuseMaster` replays both files as F2's subjects, so the report attributes `f1.fits` ΓÇö a file in another master's folder ΓÇö to F2's warning, and F1's folder files are mixed into F2's (and symmetrically, the second master built always inherits the first's files for any shared warning text).
```

## src/Starcross.Calibration/Calibrator.cs lines 301-600

Checked: src/Starcross.Calibration/Calibrator.cs lines 301-600 @ 9734416e384138bc265706d2e34287090a1ed23d
2026-12-19 10:54, qwen3.8:27b, commit a60fca80, 4.6 min, 0 reported

## src/Starcross.Calibration/Calibrator.cs lines 601-892

Checked: src/Starcross.Calibration/Calibrator.cs lines 601-892 @ 9734416e384138bc265706d2e34287090a1ed23d
2026-12-19 11:00, qwen3.8:27b, commit a60fca80, 5.8 min, 2 reported

### Q-54

Status: unchecked

```text
METHOD: OutputFor
LINE: 711: `&& manifest.Masters.Any(m => string.Equals(m.OutputFile, Path.GetFileName(plain), StringComparison.OrdinalIgnoreCase));`
INPUT: A project with one light folder and one dark folder, no user-data directory. 1) A full calibration run: the dark master is written to `<project>\masters\master-dark.fits` and calibration.json holds a dark record with OutputFile "master-dark.fits". 2) Add one more dark frame (changing the master's inputs). 3) Run calibration again restricted to a subset of the lights (CalibrationOptions.Lights non-empty).
EXPECTED: The rebuilt master replaces its old one in place, as a full run does: the "taken" check exists only so a run does not take a name held by a master it is keeping (comment at line 709), and this group's own record is superseded, so ForgetMaster removes the old record (line 735) and deletes the old file, leaving the master at master-dark.fits.
ACTUAL: Because options.Lights is non-null, line 711 counts this group's own record as "holding" the plain name, so the new master is written to a different file, master-dark-<hash>.fits (line 712). Neither ForgetMaster (lines 735ΓÇô737) nor Record (line 812) removes the old record, because both only match names equal to the new output, and Prune (lines 850ΓÇô853) skips master records entirely when a light selection is present. DeleteReplaced (lines 751ΓÇô753) is only ever called with the new path, so master-dark.fits is never deleted. calibration.json ends up holding two dark master records for the same group and both master files remain on disk.
```

### Q-55

Status: unchecked

```text
METHOD: Record
LINE: 812: `manifest.Masters.RemoveAll(m => string.Equals(m.OutputFile, file, StringComparison.OrdinalIgnoreCase));`
INPUT: A project with one dark group. 1) Run calibration with UserDataDirectory set: the master is written under the user-data folder and its record stores OutputFile as a relative path, e.g. "Cam/Canon/Masters/master-dark-<hash>.fits" (CalibrationPaths.FormatMasterOutput, lines 102ΓÇô116). 2) Turn UserDataDirectory off and change one dark frame. 3) Run calibration restricted to a subset of the lights (CalibrationOptions.Lights non-empty); the master must be rebuilt at `<project>\masters\master-dark.fits`.
EXPECTED: The superseded record is removed before the new one is added, as ForgetMaster does for records stored in either form (lines 735ΓÇô737 compare both the formatted path and the bare file name): the manifest should hold only the new record for the group.
ACTUAL: Line 812 compares only against the new record's stored form ("master-dark.fits"), which does not equal the relative path in the old record, so the old record is kept in calibration.json alongside the new one (in a light-subset run Prune never removes it, line 850), and the old master file under the user-data folder is left behind, since DeleteReplaced is only called with the new output path.
```

## src/Starcross.Cosmetic/CosmeticCorrector.cs lines 1-300

Checked: src/Starcross.Cosmetic/CosmeticCorrector.cs lines 1-300 @ 1e55ce999b9023c3ab5a67e2a24f8edc5dc10bbb
2026-12-19 11:07, qwen3.8:27b, commit a60fca80, 7.1 min, 1 reported

### Q-56

Status: unchecked

```text
METHOD: Run
LINE: `            reports.InOrder(), backend.Device.Name, meter.Report(), File.Exists(paths.DefectMapFile) ? paths.DefectMapFile : null, warnings);`
INPUT: Two lights in one run, each with its own masters (as `StageInputs` produces per calibration): light `a.fits` (64├ù48) with masters `dark-a.fits`/`flat-a.fits` **both deleted**, and light `b.fits` (64├ù48) with valid 64├ù48 masters `dark-b.fits`/`flat-b.fits` containing a hot pixel. `CosmeticCorrector.Run([a, b], ..., cpuBackend)` ΓÇö `a`'s pair is first, so it is assigned `defect-map.fits`; its map build fails ("master ΓÇª cannot be read", "No sensor defect map"), while `b`'s pair builds a real map, saves it to `defect-map-<hash>.fits`, and repairs `b` with it (`b.HotFromMap == 1`).
EXPECTED: `CosmeticReport.MapPath` names the saved sensor defect map actually used ΓÇö `ΓÇª/cosmetic/defect-map-<hash>.fits` ΓÇö per its contract "The saved sensor defect map, or null when no master can be used" (`Models.cs:48`); here a master could be used and a map was saved and used.
ACTUAL: `MapPath` is `null`, because line 111 hard-codes `paths.DefectMapFile` and that file does not exist (the first pair's failed build `Save(null, ΓÇª)` removed/never wrote it), so the CLI prints no "Defect map:" line at all and the map file that was built, saved, and used for light `b` is never named in the report.
```

## src/Starcross.Cosmetic/CosmeticCorrector.cs lines 301-396

Checked: src/Starcross.Cosmetic/CosmeticCorrector.cs lines 301-396 @ 1e55ce999b9023c3ab5a67e2a24f8edc5dc10bbb
2026-12-19 11:10, qwen3.8:27b, commit a60fca80, 3.1 min, 2 reported

### Q-57

Status: unchecked

```text
METHOD: TryReuse
LINE: `|| TryFingerprint(input.LightPath, persistence, cancellationToken) is not { } fingerprint)`
INPUT: A light "img0001.tif" was corrected in an earlier run (cosmetic.json has its entry, the output file still exists); the source file "img0001.tif" is then deleted. A second `Run` starts with that input plus another, fully usable light "img0002.tif".
EXPECTED: The missing input makes img0001 not reusable, so it is reprocessed and reported as a per-light failure with a message, while img0002 is still corrected and a CosmeticReport is returned (the class contract: "one failing never stops the others").
ACTUAL: `CosmeticFingerprint.Of` throws `FileNotFoundException` for the missing light, and `TryFingerprint`'s filter `ex is IOException or UnauthorizedAccessException` does not catch it ΓÇö `FileNotFoundException` derives from `FileLoadException`, not `IOException`. The exception propagates out of `Run` before any light is processed, so img0002 is never corrected and no report is produced.
```

### Q-58

Status: unchecked

```text
METHOD: ForgetBeforeRemaking
LINE: `.Where(i => reused[i] is null && manifest.Remove(Path.GetFileName(outputs[i])))`
INPUT: Two lights: A (a manifest entry exists for it but is stale, so it is not reusable) and B (no manifest entry, so it will be corrected). The manifest file is locked at the moment `manifest.Save` runs, so it throws IOException, but is writable again before the run ends.
EXPECTED: Because the record could not be replaced, A is not remade and its earlier entry is kept on disk (as the report message "that result was kept" asserts), while B is corrected and recorded.
ACTUAL: A's entry is removed from the in-memory manifest before the failed save, leaving the in-memory and on-disk records out of step. When B is written, `ManifestRecorder` records it and the final `SaveIfChanged` saves that same in-memory manifest, so A's entry is silently dropped from the file on disk: A's output was kept and its report claims it was, but the record no longer vouches for it, and the next run reprocesses A.
```

## src/Starcross.Debayer/Debayerer.cs lines 1-300

Checked: src/Starcross.Debayer/Debayerer.cs lines 1-300 @ 32974a9370a10d56766e083b8628f86b540949c5
2026-12-19 11:19, qwen3.8:27b, commit a60fca80, 8.7 min, 2 reported

### Q-59

Status: unchecked

```text
METHOD: Plan
LINE: `: !options.ForceRebuild && IsAlreadyColor(input.SourcePath) ? LightAction.PassOn : LightAction.Run;`
INPUT: A project whose light `c.fit` is already a three-channel image (e.g. a 32x24 three-plane FITS, as in the tests' `Scenes.ColorFrame(32, 24)`), planned with `options = new DebayerOptions(forceRebuild: true)`.
EXPECTED: `LightAction.PassOn` ΓÇö Plan is documented as "what `Run` would do for each light", and `LightAction.PassOn` is defined as "the stage has nothing to do for the light and passes it on unchanged (for example, a light that is already color)". `Debayerer.Run` for this same input returns `LightOutcome.PassedOn` ("The image already has three color channels, so it was passed on unchanged"), decodes nothing and writes nothing: `ForceRebuild` is consulted only in `TryReuse` (line 245), and the three-channel checks in the run path (resident: `resC == 3`; host: `ValidateHostFrame`'s `frame.ChannelCount == 3`) are unconditional.
ACTUAL: `Debayerer.Plan` returns `LightAction.Run` ("the stage would process it") for the already-color light whenever `ForceRebuild` is set, so the plan claims the light will be processed although the run it predicts only passes it on; without `ForceRebuild` the same input is correctly planned as `PassOn`.
```

### Q-60

Status: unchecked

```text
METHOD: ForgetBeforeRemaking
LINE: `.Where(i => reused[i] is null && manifest.Remove(Path.GetFileName(outputs[i])))`
INPUT: Light `a.fit` was debayered in an earlier run (its entry is in `debayer.json`); `a.fit` is then changed (new last-write time) so the entry is stale, and a new light `b.fit` with no entry is added. Another program holds `debayer.json` open with read-only sharing (`FileShare.Read`, as in the existing test `ARecordThatCannotBeReplacedNeverVouchesForANewerLight`) so the record can be read but not replaced, and releases it before the run ends. Then `Debayerer.Run([a, b], paths, backend, new DebayerOptions(DebayerMethod.Bilinear))` is called.
EXPECTED: `a` is not re-debayered and is reported as kept ("the record ... of the earlier result could not be replaced, so that result was kept"), with its record still in `debayer.json`, so the next run reuses it; the in-memory manifest should match the on-disk one.
ACTUAL: `a`'s entry is removed from the shared in-memory manifest before the failed save and never rolled back; `b` is processed and recorded, and when the lock is released the final `recorder.SaveIfChanged()` (line 97) succeeds and persists the manifest without `a`'s entry. The next run finds no record for `a`, re-debayers it and overwrites the file the previous run reported as kept.
```

## src/Starcross.Debayer/Debayerer.cs lines 301-600

Checked: src/Starcross.Debayer/Debayerer.cs lines 301-600 @ 32974a9370a10d56766e083b8628f86b540949c5
2026-12-19 11:27, qwen3.8:27b, commit a60fca80, 8.4 min, 3 reported

### Q-61

Status: unchecked

```text
METHOD: TryPackAndPersistResident
LINE: if (ResidentPacking.TryPackFloat32(packBackend, transferPool, outputPath, checked(width * height * 3 * sizeof(float)), cancellationToken)
INPUT: An 800├ù600 single-channel 16-bit Bayer light with a known pattern (e.g. BAYERPAT='RGGB') debayered on a backend that implements ISamplePackBackend: the 960,000-byte frame uploads to the device, the device debayers it, and the 3-channel result (800├ù600├ù3├ù4 = 5,760,000 bytes) is handed back through the pooled transfer buffer so it can be written to the result file.
EXPECTED: A 5.76 MB transfer buffer is allocated for the packed result and the debayered file is written; at the very least this one light is reported failed while the rest of the batch still completes.
ACTUAL: TransferBuffer's constructor (and EnsureCapacity) take their backing array from ArrayPool<byte>.Shared.Rent(5760000), and the shared pool refuses to rent more than 2,097,152 bytes, so it throws ArgumentOutOfRangeException. Nothing in TryPackAndPersistResident ΓåÆ TryDebayerResidentOnlyPath ΓåÆ TryDebayerResident ΓåÆ DebayerOne catches it (the only catch in DebayerOne wraps the host path and filters IOException/UnauthorizedAccessException), and FrameQueue.Run rethrows worker exceptions (catch { Drain; throw; }), so the entire debayer run aborts with no DebayerReport, breaking "one failing never stops the others"; every light with more than 174,762 pixels hits this, including standard subframes such as 3200├ù2560.
```

### Q-62

Status: unchecked

```text
METHOD: TryPackAndPersistResident
LINE: if (ResidentPacking.TryPackFloat32(packBackend, transferPool, outputPath, checked(width * height * 3 * sizeof(float)), cancellationToken)
INPUT: A 16000├ù12800 (204.8 MP) mono Bayer light debayered on the device (a 5├ù5 mosaic of an 8 MP sensor), whose 3-channel result must be packed into width├ùheight├ù3├ù4 = 2,457,600,000 bytes.
EXPECTED: The light is refused with a per-light failure, as the host path does for a frame this size (its budget check reports "needs about N bytes of memory ... only M bytes are free"); elsewhere the codebase sizes these frames in 64-bit arithmetic (e.g. LightDebayerer.HostBytesNeeded).
ACTUAL: width├ùheight├ù3├ùsizeof(float) is evaluated as int, 2,457,600,000 exceeds int.MaxValue, and the checked context throws OverflowException before any buffer is requested; it is caught nowhere on the resident path and FrameQueue.Run rethrows it, so the whole batch of lights dies with an arithmetic overflow instead of one failed light.
```

### Q-63

Status: unchecked

```text
METHOD: TryDebayerResidentFramePath
LINE: var outFrame = LightDebayerer.BuildFrame(debayeredChannels!, dw, dh, rMeta, resPattern, options.Method);
INPUT: A 16000├ù12800 (204.8 MP) mono Bayer light that reaches the device-to-host frame path: the resident-only debayer is unavailable, the device debayers to host channels (3 ├ù 204,800,000 floats, 2.46 GB, which fit in memory), and the channels are now being assembled into the output ImageFrame.
EXPECTED: The light is written, or it fails on its own; the byte count of a 3-channel float frame should be computed in 64 bits, as LightDebayerer.HostBytesNeeded and LightAligner.HostBytesNeeded do.
ACTUAL: LightDebayerer.BuildFrame computes new byte[3 * size * sizeof(float)] in unchecked int arithmetic: 3 ├ù 204,800,000 ├ù 4 wraps to ΓêÆ1,837,367,296, and new byte[] throws ArgumentException on the negative length; nothing between this call and Debayerer.Run catches it and FrameQueue.Run rethrows it, so the whole batch dies instead of one light failing.
```

## src/Starcross.Debayer/Debayerer.cs lines 601-731

Checked: src/Starcross.Debayer/Debayerer.cs lines 601-731 @ 32974a9370a10d56766e083b8628f86b540949c5
2026-12-19 11:32, qwen3.8:27b, commit e9f6a077, 4.6 min, 3 reported

### Q-64

Status: unchecked

```text
METHOD: PersistDebayerResult
LINE:             return result;
INPUT: A standalone run (persistence is null, so line 66 creates a BackgroundWriteQueue) that debayers a light; the output write throws an IOException on the worker thread (e.g. the disk is full).
EXPECTED: The light's result is a failed one with a write-failure message, exactly as the synchronous branch of this method lets the exception reach the caller (DebayerOne, lines 317-319), which returns a Failed LightResult.
ACTUAL: The catch block swallows the IOException and only sends a failure through the onWritten side channel, but the method still returns the original success result (Outcome Processed, FailureMessage null). DebayerOne returns that as the light's result (line 310), so the run records the light as processed and successful even though its output file was never written - and because a pre-existing older file at that path is only deleted in pipeline mode (line 118), in standalone mode that stale file from an earlier run stays in place as if it were the new result.
```

### Q-65

Status: unchecked

```text
METHOD: PersistDebayerResult
LINE:             onWritten?.Invoke(result);
INPUT: A pipeline run (persistence non-null) that debayers a light; the queued output write then fails on the worker thread (e.g. the output folder is read-only, so UnauthorizedAccessException is thrown from the write action).
EXPECTED: The light is recorded as produced only after its file has been written, and the failure is turned into a failed result for that light via onWriteError, as in the other two branches of this method.
ACTUAL: onWritten - which in Run (lines 69-78) records the light as a success in the manifest, saved by recorder.SaveIfChanged() in the finally block (line 97) - is invoked before the write is even enqueued (line 684), and the persistence branch never references onWriteError. The worker failure is captured only into AsyncPersistencePipeline's internal error state (AsyncPersistencePipeline.cs lines 236-261), so the light's result stays a success, the manifest still vouches for an output file that does not exist, and the failure surfaces (if at all) later as a raw exception from WaitForPath/FlushAll rather than as a failed result for this light.
```

### Q-66

Status: unchecked

```text
METHOD: ValidateHostFrame
LINE:         if (frame.ChannelCount == 3)
INPUT: A list of lights that includes one 4-plane light (a FITS file with NAXIS=3 and four planes) alongside at least one normal 1-channel light.
EXPECTED: That light is refused with a per-light failure message and the other lights are still debayered, per the class contract "one failing never stops the others" (line 16).
ACTUAL: Only the 3-channel case is handled; a 4-channel frame passes validation and is handed to LightDebayerer.Debayer, which throws ArgumentException("Only a single-plane mosaic frame can be debayered.") (LightDebayerer.cs lines 35-38). That type is not among the IOException/UnauthorizedAccessException caught at DebayerOne (line 317), so it propagates out of the work item and aborts the entire run, leaving the other lights unprocessed, instead of being reported as a failure of that one light.
```

## src/Starcross.Pipeline/Settings/SettingCatalog.cs lines 1-300

Checked: src/Starcross.Pipeline/Settings/SettingCatalog.cs lines 1-300 @ 3f0daa4b2fdf9e2d585381aecf63d8bcc07840f7
2026-12-19 11:37, qwen3.8:27b, commit e9f6a077, 4.6 min, 0 reported

## src/Starcross.Pipeline/Settings/SettingCatalog.cs lines 301-353

Checked: src/Starcross.Pipeline/Settings/SettingCatalog.cs lines 301-353 @ 3f0daa4b2fdf9e2d585381aecf63d8bcc07840f7
2026-12-19 11:39, qwen3.8:27b, commit e9f6a077, 2.5 min, 0 reported

## src/Starcross.Pipeline/StageInputs.cs lines 1-300

Checked: src/Starcross.Pipeline/StageInputs.cs lines 1-300 @ 084a211d9968d2bc4206ab0fa6121f206e9bdebe
2026-12-19 11:44, qwen3.8:27b, commit e9f6a077, 5.1 min, 0 reported

## src/Starcross.Pipeline/StageInputs.cs lines 301-600

Checked: src/Starcross.Pipeline/StageInputs.cs lines 301-600 @ 084a211d9968d2bc4206ab0fa6121f206e9bdebe
2026-12-19 11:51, qwen3.8:27b, commit e9f6a077, 6.6 min, 1 reported

### Q-67

Status: unchecked

```text
METHOD: NumberOf
LINE: `var found = exact.Count > 0 ? exact : [.. numbers.Where(n => LightNames.Matches(Path.GetFileName(n.Light), input))];`
INPUT: A project with a single light `C:\pics\defect-map.fits` (base name equal to the defect map name, `MapName = "defect-map"`) that has a recorded frame number (so `FrameIds.Of(project, FrameType.Light, l)` returns one, e.g. "7"). Cosmetic correction is on and its copy was saved, so the corrected file is named `corrected\defect-map-<8hex>.fits` (`CosmeticPaths.OutputFile` line 64ΓÇô69 forces the hash for the map name) and `ForQuality` gets its input path from that working copy (or from the equally hash-suffixed debayered copy in `AlignCandidates`).
EXPECTED: `NumberOf` returns the light's recorded number "7" ΓÇö it is the only light in `numbers`, so it is unambiguous, and the method's own contract (`found.Count == 1 ? found[0].Id : null`) says a uniquely matched light gets its number.
ACTUAL: It returns `null`. `exact` never matches (the input is the working copy's path, not the light's path), and `LightNames.Matches("defect-map.fits", "ΓÇª\defect-map-<8hex>.fits")` fails all three comparisons ΓÇö full file name, stem (`defect-map` vs `defect-map-<8hex>`), and extension-stripped name (LightNames.cs lines 16ΓÇô25) ΓÇö so `found` is empty and the quality input is built with no frame number for a light whose number is known. The same input shape occurs with two lights sharing a base name (e.g. `A\1.fits`, `B\1.fits`), whose copies are hash-named `1-<hex>.fits`: their recorded numbers are likewise silently dropped instead of being resolved via the deterministic hash that the rest of this file computes.
```

## src/Starcross.Pipeline/StageInputs.cs lines 601-900

Not checked, to be tried again: 2026-12-19 12:03, qwen3.8:27b, commit a10bde24, 12.6 min

```text
API Error: Claude's response exceeded the 128000 output token maximum. To configure this behavior, set the CLAUDE_CODE_MAX_OUTPUT_TOKENS environment variable.
```

## src/Starcross.Pipeline/StageInputs.cs lines 901-1055

Checked: src/Starcross.Pipeline/StageInputs.cs lines 901-1055 @ 084a211d9968d2bc4206ab0fa6121f206e9bdebe
2026-12-19 12:10, qwen3.8:27b, commit a10bde24, 6.5 min, 3 reported

### Q-68

Status: unchecked

```text
METHOD: ForStretch
LINE: if (UsesDenoise(project, options) is { } denoise)
INPUT: A project where the stack exists; a sharpened image was saved while sharpening was on, then sharpening was switched off; with sharpening off, `starcross denoise run` was done (so the saved denoise image was made from the unsharpened linear image and is current for that input, with denoise still on and unchanged); then `starcross stretch run <project> --sharpen` (Program.Stretch.cs:124 passes useSavedSharpened: sharpen)
EXPECTED: --sharpen means "count the saved sharpened image as the sharpen stage's output" (its stated purpose: "Add --sharpen to use it", Program.Denoise.cs:201, and the codebase computes the denoise input with the flag, e.g. Program.Denoise.cs:204). With the saved sharpened image in play, the saved denoise image ΓÇö made from a different input ΓÇö is no longer current, so the stretch should read the saved sharpened image
ACTUAL: UsesDenoise (StageInputs.cs:922) checks the denoise result's currency with `ForDenoise(project, options)`, i.e. the flag is dropped, so the denoise input is the unsharpened linear image, the denoise image counts as current, and the stretch silently reads denoise/denoise.fits ΓÇö the --sharpen flag is ignored with no notice, even though line 952 honors the flag for the sharpen fallback
```

### Q-69

Status: unchecked

```text
METHOD: ChooseReference
LINE: && inputs.FirstOrDefault(i => string.Equals(Path.GetFullPath(i.Path), Path.GetFullPath(recorded), StringComparison.OrdinalIgnoreCase)) is { } found)
INPUT: quality.json is hand-edited so its referencePath is the empty string "" (QualityManifest.Load tolerates damaged or hand-edited records by design ΓÇö it "never throws" ΓÇö and stores "" in ReferencePath); the user chose no reference (options.Reference is null) and quality is enabled; any align operation (e.g. `starcross align check`)
EXPECTED: the recorded reference does not name one of the inputs, so the method falls back to the first light by capture time (or the caller reports it as not one of the project's lights)
ACTUAL: `recorded is { }` passes for "", and `Path.GetFullPath(recorded)` at line 982 throws ArgumentException ("Empty path name is not allowed") out of ChooseReference, crashing AlignStage.Check (AlignStage.cs:28 has no try/catch) instead of falling back
```

### Q-70

Status: unchecked

```text
METHOD: ReadObservationDate
LINE: for (var blocks = 0; blocks < 64; blocks++)
INPUT: a FITS light whose header is longer than 64 blocks (184,320 bytes) and whose DATE-OBS card sits past that point (e.g. a file with a large header, hand-built or from an instrument that writes many keyword blocks)
EXPECTED: the DATE-OBS value is parsed and returned (the docstring only promises null "when there is none or the file is not FITS")
ACTUAL: the loop gives up after 64 blocks and returns null, so the light is treated as having no capture time, ordered last by `OrderBy(i => i.CaptureTime ?? DateTimeOffset.MaxValue)` (StageInputs.cs:636), and "the first by capture time" reference choice (ChooseReference, line 996) can pick a different light than the one captured first
```

## src/Starcross.App.Core/Projects/ProjectTreeViewModel.cs lines 1-300

Not checked, to be tried again: 2026-12-19 12:22, qwen3.8:27b, commit a10bde24, 11.8 min

```text
API Error: 500 no user query found in messages. This is a server-side issue, usually temporary ΓÇö try again in a moment. If it persists, check your inference gateway (localhost:11434).
```

## src/Starcross.App.Core/Projects/ProjectTreeViewModel.cs lines 301-600

Checked: src/Starcross.App.Core/Projects/ProjectTreeViewModel.cs lines 301-600 @ 1380df3b5925a1435ad6c4df13f03b965302d401
2026-12-19 12:29, qwen3.8:27b, commit 832475d8, 7.1 min, 0 reported

## src/Starcross.App.Core/Projects/ProjectTreeViewModel.cs lines 601-900

Checked: src/Starcross.App.Core/Projects/ProjectTreeViewModel.cs lines 601-900 @ 1380df3b5925a1435ad6c4df13f03b965302d401
2026-12-19 12:38, qwen3.8:27b, commit a047c958, 8.7 min, 1 reported

### Q-71

Status: unchecked

```text
METHOD: Standing
LINE: `foreach (var file in files.Where(f => !string.Equals(Text(kind, f), common.Key, StringComparison.OrdinalIgnoreCase)))`
INPUT: A light group of 3 lights recording GAIN=100, EXPOSURE=300 s, with two dark sets of the same night: set A with 2 files that record GAIN=100 but no EXPOSURE, and set B with 1 file that records EXPOSURE=300 but no GAIN. Since no dark set records both gain and exposure, `Matcher.Darks`'s `Preferred(...)` falls back to all sets, and the Darks line lists all 3 files, so `Standing` runs with 3 files.
EXPECTED: File B holds no gain at all, so its Gain cell should show the no-value mark "ΓÇô" without a stand-out flag (a missing value is not a value standing out; the temperature branch of the same method, line 718, already excludes files with no temperature from being marked).
ACTUAL: The Gain texts are "100", "100", ""; "100" is the majority (2 of 3, `common.Count() * 2 > files.Count`), so file B is marked as standing out for Gain. Its cell is created with `Highlighted = true` and empty `Text`, so `TreeColumn.Display` renders a bare "Γû▓ " with no number, and the row's accessible name gains an orphan " stands out" phrase (from `Format("Tree_StandsOut", "")`) with no value in front of it.
```

## src/Starcross.App.Core/Projects/ProjectTreeViewModel.cs lines 901-912

Checked: src/Starcross.App.Core/Projects/ProjectTreeViewModel.cs lines 901-912 @ 1380df3b5925a1435ad6c4df13f03b965302d401
2026-12-19 12:41, qwen3.8:27b, commit a047c958, 3.5 min, 0 reported

## src/Starcross.Compute.Gpu/ComputeSharpBackend.cs

Checked: src/Starcross.Compute.Gpu/ComputeSharpBackend.cs @ 63f7f4ed3e5da23106d76a669def906e45bb056f
2026-12-19 12:45, qwen3.8:27b, commit 4829f272, 3.6 min, 0 reported

## src/Starcross.Normalize/LocalNormalizer.cs lines 1-300

Checked: src/Starcross.Normalize/LocalNormalizer.cs lines 1-300 @ c5e475246fff4784b2e1eb334dd9c18cf32cb059
2026-12-19 12:51, qwen3.8:27b, commit 4829f272, 6.2 min, 2 reported

### Q-72

Status: unchecked

```text
METHOD: Finish
LINE:                 return Report();
INPUT: Two lights with a GPU backend: light L1 completes successfully but contains 1234567 non-finite pixels (its report has NonFiniteValues = 1234567); light L2's kernel fails with a GpuException, so the loop stops. Finish is then called with lights.GpuFailure != null.
EXPECTED: The spec (specs/039-local-normalization/spec.md, line 67) says the run "warns with the number of non-finite values per light", and both other paths of this class (the success path at line 279 and AllReused at line 140) add the per-light non-finite warning to the report. The returned NormalizeReport.Warnings should contain L1's "1234567 non-finite input values" warning.
ACTUAL: Because lights.GpuFailure is not null, Finish returns at line 275 before reaching _warnings.AddRange(NonFiniteWarnings(reached)) at line 279, so L1's non-finite warning is dropped from the report's Warnings even though L1's own per-light report carries the count.
```

### Q-73

Status: unchecked

```text
METHOD: NonFiniteWarnings
LINE:             $"{Path.GetFileName(light.Input.ImagePath)}: {light.NonFiniteValues:N0} non-finite input values were met; those pixels are marked as having no data."));
INPUT: One light whose report has NonFiniteValues = 1234567, on a machine whose locale is de-DE (or fr-FR), i.e. CurrentUICulture is not en-US.
EXPECTED: The count is written with invariant grouping, as the code explicitly intends by passing CultureInfo.InvariantCulture to string.Create: "1,234,567 non-finite input values were met".
ACTUAL: The {light.NonFiniteValues:N0} format item is applied when the interpolated string argument is built, which string.Format does with CultureInfo.CurrentUICulture; the InvariantCulture argument is received only after the number is already formatted, so on a de-DE machine the warning reads "1.234.567 non-finite input values..." (fr-FR: "1 234 567") ΓÇö the digit separator in the warning changes with the machine's language setting.
```

## src/Starcross.Normalize/LocalNormalizer.cs lines 301-311

Checked: src/Starcross.Normalize/LocalNormalizer.cs lines 301-311 @ c5e475246fff4784b2e1eb334dd9c18cf32cb059
2026-12-19 12:54, qwen3.8:27b, commit ede597ba, 2.5 min, 1 reported

### Q-74

Status: unchecked

```text
METHOD: RemoveEarlierResults
LINE: File.Delete(light.OutputCoveragePath);
INPUT: A light (e.g. star_001) that was processed in an earlier run and is refused in the current run, where its earlier image `normalized\star_001.fit` is open by another process (a FITS viewer has it locked) while its earlier coverage map `normalized\star_001_coverage.fit` is not locked
EXPECTED: The method's stated purpose (line 292: "an earlier result of a refused light must not stay there") is met for everything that can be removed: the coverage map, whose deletion would succeed, is deleted, and the warning names the file that could not be removed
ACTUAL: The two deletes share one try block, so the IOException from `File.Delete(light.OutputImagePath)` jumps to the catch and `File.Delete(light.OutputCoveragePath)` is never attempted; the stale coverage map of the refused light stays in the normalized folder, and the warning "The earlier normalized result of star_001.fit could not be removed" does not say which of the two files failed
```

## src/Starcross.Sharpen/Sharpener.cs lines 1-300

Checked: src/Starcross.Sharpen/Sharpener.cs lines 1-300 @ 050fab5d23abd8fc65c6a6fd04fe5cd5b38447ff
2026-12-19 13:03, qwen3.8:27b, commit ede597ba, 8.8 min, 2 reported

### Q-75

Status: unchecked

```text
METHOD: Measure
LINE: (medians[c], maxima[c]) = ComputeMedianAndMax(chArrays[c], countPlane);
INPUT: an image with a channel whose pixels are all 2├ù10^38 (a finite float, above float.MaxValue/2) and counts 3 ΓÇö the same class of input the project's own BVA test exercises with float.MaxValue (FrobozzBvaTests.PixelValuesAtTheFormatLimitDoNotCrash)
EXPECTED: statistics.Median[0] equals 2├ù10^38, the median of a constant plane, and stays below the reported Maximum
ACTUAL: MedianFloat (line 848) computes `0.5f * (vals[(n / 2) - 1] + vals[n / 2])`; with an even number of samples the float addition of two values above 1.7├ù10^38 overflows to +Inf, so Measure returns `Median` = +Infinity, which exceeds its own `Maximum`, and it also uses `+inf` as the fill value at line 248 (`FillNoData(lum, effectiveCounts, (float)medLum)`); downstream, ProcessPlanes fills no-data pixels with `(float)stats.Median.Average()` = +inf (line 548), poisoning the deconvolution with NaN
```

### Q-76

Status: unchecked

```text
METHOD: Measure
LINE: double[] detailNoise = MeasureDetailNoise(
INPUT: a star image with deconvolution > 0 and no-data pixels (count 0, value NaN) in the central 64├ù64 measurement patch, e.g. a masked region covering most of that patch
EXPECTED: the detail noise is measured on the same plane the full run deconvolves ΓÇö ProcessPlanes fills no-data pixels with the median before deconvolving (line 548, FillNoData)
ACTUAL: MeasureDetailNoise copies the raw, unfilled luminance into the patch and runs Deconvolution.Run on it (lines 708-735), where NaN pixels are silently replaced with 1e-6 (`d[i] = v > 1e-6f ? v : 1e-6f`, Deconvolution.cs line 77), deconvolving a dark hole instead of sky; the count-0 pixels are then excluded from the |detail| median, and when most of the patch is no-data `absDet` is empty and DetailNoise falls back to the white-noise heuristic `pixelNoise ├ù [0.8908, 0.2007, 0.0855]` (line 757) ΓÇö a shrinkage threshold unrelated to the post-deconvolution detail noise the actual run produces
```

## src/Starcross.Sharpen/Sharpener.cs lines 301-600

Checked: src/Starcross.Sharpen/Sharpener.cs lines 301-600 @ 050fab5d23abd8fc65c6a6fd04fe5cd5b38447ff
2026-12-19 13:10, qwen3.8:27b, commit ede597ba, 6.9 min, 3 reported

### Q-77

Status: unchecked

```text
METHOD: SettledWithoutReading
LINE: RemoveStaleImage(paths.ImageFile);
INPUT: An earlier run sharpened this light, so paths.ImageFile exists. Another program holds that file open (FileShare.Read). The user then re-runs with both strengths at zero (SharpenOptions.Default), which reaches this branch.
EXPECTED: A SharpenReport is returned: Skipped("Both deconvolution and sharpening strengths are 0.") if deletion succeeds, or Failed if it cannot be deleted ΓÇö the module's contract is that file problems end a run as a report, "instead of throwing" (CorruptPictureTests), and the same held-image condition on the sharpened path yields Failed (AnImageHeldByAnotherProgramFailsTheRunAndLeavesNoRecord).
ACTUAL: File.Delete inside RemoveStaleImage throws UnauthorizedAccessException; nothing in Run wraps this call in a try/catch, so Run propagates the exception to the caller instead of returning a SharpenReport (the same uncaught call also sits in Skip at line 529).
```

### Q-78

Status: unchecked

```text
METHOD: Run
LINE: Directory.CreateDirectory(paths.StageFolder);
INPUT: A sharpening run that gets as far as writing the result (not a skip), where paths.StageFolder does not exist yet and its parent directory is not writable.
EXPECTED: A Failed SharpenReport, as the immediately following write is handled (lines 458ΓÇô465 catch IOException/UnauthorizedAccessException and return outcomes.Failed).
ACTUAL: Directory.CreateDirectory throws UnauthorizedAccessException outside any try/catch, so Run propagates the exception instead of returning a report.
```

### Q-79

Status: unchecked

```text
METHOD: SettledWithoutReading
LINE: return outcomes.Failed("There is no linear image to sharpen.");
INPUT: options = new SharpenOptions(amount: 0.4, enabled: false), and input.ImagePath does not exist.
EXPECTED: The run ends Skipped("Sharpening is switched off.") ΓÇö the !options.Enabled branch (line 480) is the code's own ending for a switched-off section, and a disabled section does nothing, so the missing input should not fail it.
ACTUAL: The File.Exists check runs before the Enabled check, so with the section switched off the same input ends Failed("There is no linear image to sharpen.") ΓÇö the ending depends on an unrelated file existing.
```

## src/Starcross.Sharpen/Sharpener.cs lines 601-900

Checked: src/Starcross.Sharpen/Sharpener.cs lines 601-900 @ 050fab5d23abd8fc65c6a6fd04fe5cd5b38447ff
2026-12-19 13:19, qwen3.8:27b, commit c3330007, 9.1 min, 0 reported

## src/Starcross.Sharpen/Sharpener.cs lines 901-914

Checked: src/Starcross.Sharpen/Sharpener.cs lines 901-914 @ 050fab5d23abd8fc65c6a6fd04fe5cd5b38447ff
2026-12-19 13:20, qwen3.8:27b, commit c3330007, 1.2 min, 1 reported

### Q-80

Status: unchecked

```text
METHOD: RemoveStaleImage
LINE: if (File.Exists(imageFile)) { File.Delete(imageFile); } (Sharpener.cs:909ΓÇô911)
INPUT: A project whose sharpen stage already ran, where the user has created a folder (or a directory junction) named `sharpen.fits` inside the stage folder `<working>\sharpen\` ΓÇö e.g. via `mkdir` ΓÇö and then runs the sharpen stage with both strengths at 0 (`Deconvolution = 0`, `Amount > 0` not set, `Enabled = true`), so `SettledWithoutReading` reaches line 487. (Same trigger with any process holding `sharpen.fits` open, e.g. a FITS viewer: then `File.Delete` fails with a sharing violation.)
EXPECTED: The stale-image removal is best-effort: the run reports the normal skip ("Both deconvolution and sharpening strengths are 0.") and the stage/pipeline outcome is Skipped, exit code 0.
ACTUAL: `File.Exists` follows the entry and returns true even though it is a directory, then `File.Delete` throws `UnauthorizedAccessException` ("Access to the path ... is denied") ΓÇö or `IOException` for the locked file. Neither `SettledWithoutReading` nor `Skip` nor `Run` catches it: in the pipeline `SharpenStage` only catches `SharpenException`, so the exception reaches the blanket handler in `PipelineRunner.cs:842` and the whole run is recorded as Failed with an unexpected exception; via the CLI it hits the generic handler in `Program.Backend.cs:213` and the command exits 1 with a raw OS error message instead of the skip report.
```

## src/Starcross.Stack/Stacker.cs lines 1-300

Checked: src/Starcross.Stack/Stacker.cs lines 1-300 @ 221725a50d56eebd628bac72781460124a774ffb
2026-12-19 13:23, qwen3.8:27b, commit c3330007, 2.5 min, 2 reported

### Q-81

Status: unchecked

```text
METHOD: IsCurrent
LINE: catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
INPUT: A project was stacked successfully (stack.json saved). One aligned light image file is then deleted from the working folder (e.g. the user cleaned up, or re-ran alignment and that light was refused while the other lights are unchanged). The user runs the stack again ΓÇö via the public `Stacker.Plan`/`Stacker.Run` (the CLI allows this with `--allow-missing-files`, and the pipeline's stage check calls `Plan` with no such gate).
EXPECTED: The saved record's fingerprint check cannot be completed for the missing file, so `IsCurrent` reports it stale (returns false). `Plan` returns `LightAction.Run`; `Run` opens the lights, refuses the missing one with the designed message ("the aligned image does not exist ΓÇª Run alignment first.", LightSource.cs:157), and stacks the remaining lights.
ACTUAL: `StackFingerprint.Of` (StackManifest.cs:26) throws `FileNotFoundException` for the missing file; `FileNotFoundException` derives from `FileLoadException`, not `IOException`, so the filter at line 111 does not catch it. The exception escapes `IsCurrent` out of `Plan` and `Run` as an unhandled `FileNotFoundException` instead of a refusal report.
```

### Q-82

Status: unchecked

```text
METHOD: IsCurrent
LINE: if (Fingerprint(inputs[i], options) != record.Inputs[i])
INPUT: Two lights with `UseScoreWeighting = true`. Quality verdicts score them 1 and 4; the stack runs and is saved ΓÇö the record in stack.json stores each input's `Score` (Stacker.cs:165, Stacker.cs:193). Frame quality is then re-run and one light's score is corrected from 4 to 1; the aligned image/coverage files are untouched (same name, size, last-write time). The stack is run again with the same options.
EXPECTED: The weights changed (from 1/5 and 4/5 to equal weights), so the saved stack is stale and must be recomputed with the new weights.
ACTUAL: `StackInputFingerprint` is a positional record over `(Image, Coverage)` with `Score` as an init-only property (StackManifest.cs:34-37), so `record.Inputs[i]` equality ignores `Score`. `IsCurrent` returns true and `TryReuse` hands back the old 1:4-weighted stack, never re-weighting it.
```

## src/Starcross.Stack/Stacker.cs lines 301-600

Checked: src/Starcross.Stack/Stacker.cs lines 301-600 @ 221725a50d56eebd628bac72781460124a774ffb
2026-12-19 13:27, qwen3.8:27b, commit c3330007, 4.7 min, 1 reported

### Q-83

Status: unchecked

```text
METHOD: Combine
LINE: var reference = usable[0];
INPUT: `Stacker.Run` with three aligned lights [A, B, C] that all open with the same width/height/channels but different original headers (e.g. A's FITS header has EXPTIME 60, C's has EXPTIME 300), with C chosen as the reference (so `referenceIndex` is 2, not 0)
EXPECTED: the written FITS stack carries the reference's (C's) header entries ΓÇö the same light the run matched brightness against and the messages call "the reference" ΓÇö with the STACK* cards added to it
ACTUAL: the stack is written with A's header entries, because `Combine` resolves its `reference` as `usable[0]` (the first usable light in input order) and passes it to `Write`, which builds the output `Entries` from `reference.Metadata` (Stacker.cs line 667); `usable[0]` is A, so the output stack inherits a different light's original header cards (EXPTIME 60, etc.) while every other part of the run used C as the reference
```

## src/Starcross.Stack/Stacker.cs lines 601-753

Checked: src/Starcross.Stack/Stacker.cs lines 601-753 @ 221725a50d56eebd628bac72781460124a774ffb
2026-12-19 13:30, qwen3.8:27b, commit c3330007, 2.9 min, 2 reported

### Q-84

Status: unchecked

```text
METHOD: Write
LINE: File.Move(countPartial, paths.CountFile, overwrite: true);
INPUT: A previous stack exists (stacked/stack.fits, stacked/stack.count.fits, stack.json). Another process (e.g. a FITS viewer) keeps stacked/stack.count.fits open with exclusive sharing, then a stacking run completes and reaches Write: the probe of stack.fits succeeds, stack.json is deleted, stack.fits.partial is moved over stack.fits, and the move of stack.count.fits.partial fails with a sharing-violation IOException (caught at the catch clause for IOException/UnauthorizedAccessException).
EXPECTED: The method's own summary says it writes both files beside their final names and moves them into place "so a failure leaves the earlier pair as it was" ΓÇö the run should report a write failure and the earlier image and count pair should still be on disk together.
ACTUAL: The image file has already been replaced with the new stack while stack.count.fits still holds the previous run's count map (and the old stack.json manifest is already deleted), leaving a new image beside an old count map on disk; the report says "The stack could not be written" while the two output files no longer belong to the same stack.
```

### Q-85

Status: unchecked

```text
METHOD: Write
LINE: new MetadataEntry("STACKKAP", Num(options.KappaLow == options.KappaHigh ? options.KappaLow : options.Kappa), "rejection strength in standard deviations", MetadataOrigin.FitsCard),
INPUT: `new StackOptions(StackMethod.SigmaClip, 1.5, 5, 5, true, 10_000, false, 0.7, 2, 4)` with 10 lights where some values are rejected. The combination runs with KappaLow=2 and KappaHigh=4 (BandCombiner.JobFor and the GPU/reference kernels read only KappaLow/KappaHigh), and Write stores the metadata.
EXPECTED: The card whose comment is "rejection strength in standard deviations" should reflect the strengths the run actually used, as the STACKKPL and STACKKPH cards do (2 and 4).
ACTUAL: STACKKAP is written as 1.5, the original `StackOptions.Kappa` value, which no code path in the stack (BandCombiner, the stack jobs, the reference implementations) ever used for rejection, so the written file records a rejection strength that did not happen while the sides that did are in separate cards.
```

## src/Starcross.App/Views/AsteroidDetectionPanel.xaml.cs

Not checked, to be tried again: 2026-12-19 13:43, qwen3.8:27b, commit 2ab98e99, 12.7 min

```text
API Error: 500 no user query found in messages. This is a server-side issue, usually temporary ΓÇö try again in a moment. If it persists, check your inference gateway (localhost:11434).
```

## src/Starcross.Background/GradientPass.cs lines 1-300

Checked: src/Starcross.Background/GradientPass.cs lines 1-300 @ cdc0f1e50221f62239135458837a7b91ed282626
2026-12-19 13:48, qwen3.8:27b, commit a35db15a, 5.2 min, 2 reported

### Q-86

Status: unchecked

```text
METHOD: Subtract
LINE: `_model[target + i] = fit.Enough ? _model[target + i] - kept : 0f;`
INPUT: A 48├ù16 mono stack (cell size 8, so 12 cells) whose values rise linearly from 90 to 115 across the six columns, so the linear fit succeeds with surface S(u) = 102.5 + 15u and the kept level is 102.5. One pixel in the rightmost column (x = 46, u Γëê 0.9375) has count 0 and value 0; every other pixel has count 1.
EXPECTED: At that pixel the pass subtracts nothing ΓÇö surface-subtract returns exactly 0 there (count is not > 0), exactly as a channel with nothing fitted gets ΓÇö so the removed-surface plane should record 0, keeping the stated invariant "result plus removed equals input" and matching the all-zero model plane written for a channel with no fit.
ACTUAL: The corrected pixel is 0, but because `fit.Enough` is true the plane keeps the fitted surface minus the level there (Γëê 102.5 + 15┬╖0.9375 ΓêÆ 102.5 Γëê 14), so the saved "removed" surface is nonzero at a pixel where nothing was removed and result plus removed (14) does not equal the input (0).
```

### Q-87

Status: unchecked

```text
METHOD: MarkWithoutData
LINE: `if (counts[i] <= 0f || !finite)`
INPUT: One pixel of a channel with a finite value (e.g. 5) and a NaN in its count plane (a hand-edited count file); all other pixels have count 1 and finite values, and the channel otherwise has enough cells to fit.
EXPECTED: The pixel counts as no data consistently: surface-subtract already returns exactly 0 there (its test is `count > 0f`, false for NaN), the sky mean in KeepSurface already excludes it (`counts[i] > 0f` is false), and the no-data mask should therefore mark it and `PixelsWithoutData` should count it.
ACTUAL: `NaN <= 0f` is false and the value is finite, so the mask is not set and `PixelsWithoutData` is one less than the number of pixels the pass actually zeroed, while the corrected image is 0 at that pixel and the cell containing it can still be reported as used in the cell map.
```

## src/Starcross.Background/GradientPass.cs lines 301-307

Checked: src/Starcross.Background/GradientPass.cs lines 301-307 @ cdc0f1e50221f62239135458837a7b91ed282626
2026-12-19 13:49, qwen3.8:27b, commit a35db15a, 0.7 min, 0 reported

## src/Starcross.Cli/Program.Run.cs lines 1-300

Checked: src/Starcross.Cli/Program.Run.cs lines 1-300 @ 2b18b46dc980e958d86f183b8d328d61c0cb9a9a
2026-12-19 13:57, qwen3.8:27b, commit a35db15a, 7.5 min, 1 reported

### Q-88

Status: unchecked

```text
METHOD: BuildRunCommand
LINE:                 (noNormalize, "normalize.enabled", () => "false"),
INPUT: A project whose normalize stage is on (the built-in default, per the `--normalize` description "on unless the project turns it off"), and the command `starcross run project.starcross --no-normalize false`
EXPECTED: `--no-normalize false` leaves the normalize stage on, matching the program's own documented convention for `--no-*` switches ΓÇö the `Negated` helper's summary ("A switch of the form --no-x turns the setting off; --no-x false turns it on") and its use for every other negative flag in this same command (`--no-cosmetic`, `--no-quality`, `--no-match`, `--no-gradient`, `--no-color-background`, `--no-color-white-balance`, and `--stretch-no-stars`)
ACTUAL: `GivenSettings` unconditionally stores "false" for `normalize.enabled` whenever `--no-normalize` was typed, regardless of its value, so the stage is switched off; the guard at line 150 does not fire because `--normalize` was not given
```

## src/Starcross.Cli/Program.Run.cs lines 301-580

Checked: src/Starcross.Cli/Program.Run.cs lines 301-580 @ 2b18b46dc980e958d86f183b8d328d61c0cb9a9a
2026-12-19 14:03, qwen3.8:27b, commit a35db15a, 6.5 min, 2 reported

### Q-89

Status: unchecked

```text
METHOD: TryApplyMosaicOverrides
LINE:             if (feather is < MosaicSettings.SmallestFeather or > MosaicSettings.LargestFeather)
INPUT: starground run <project>.starcross --mosaic-feather-width NaN (System.CommandLine parses "NaN" invariantly, so args.MosaicFeatherWidth is the non-null value double.NaN)
EXPECTED: the same clean refusal as for --mosaic-feather-width 0 or 20000: "error: --mosaic-feather-width must be from 1 to 10000 pixels." on the error stream and exit code 2
ACTUAL: NaN is neither < 1 nor > 10000, so the check passes; line 464 then does mosaic with { FeatherWidth = NaN }, and the MosaicSettings.FeatherWidth init validator (value is >= 1 and <= 10000) throws ArgumentOutOfRangeException. RunPipeline has no catch on this path (only ProjectFileException is caught), so it escapes the command: the session handler prints "error: Starcross stopped because of an unexpected problem.", writes a crash report, and exits 1.
```

### Q-90

Status: unchecked

```text
METHOD: TryApplyMosaicOverrides
LINE:                 Console.Error.WriteLine($"error: --mosaic-feather-width must be from {MosaicSettings.SmallestFeather} to {MosaicSettings.LargestFeather} pixels.");
INPUT: OS culture set to German (de-DE) or French (fr-FR), then starground run <project>.starcross --mosaic-feather-width 0
EXPECTED: the bound printed invariantly, as every other numeric diagnostic in this command does (--kappa and --iterations both use CultureInfo.InvariantCulture): "must be from 1 to 10000 pixels."
ACTUAL: MosaicSettings.LargestFeather is a double (10000.0) interpolated with the current culture, so the message reads "must be from 1 to 10.000 pixels." (de-DE) or "10 000" (fr-FR) ΓÇö and the token as printed is not what the invariant option parser would read: pasting "10.000" back into --mosaic-feather-width is accepted as 10, not 10000.
```

## src/Starcross.Core/Catalog/FolderIndexer.cs lines 1-300

Checked: src/Starcross.Core/Catalog/FolderIndexer.cs lines 1-300 @ d1d2e10721d4ae0dae10d6d467680e45de04b928
2026-12-19 14:09, qwen3.8:27b, commit 386524bc, 6.3 min, 1 reported

### Q-91

Status: unchecked

```text
METHOD: CollectFilesAsync
LINE: var everything = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
INPUT: Index a folder such as `C:\Shots` that holds `C:\Shots\M42\light_01.fits` and a hidden-and-system subfolder `C:\Shots\$RECYCLE.BIN\deleted.fits` (as left by deleting a frame into the recycle bin inside the indexed folder). The caller is `CatalogSyncService.IndexFoldersWithCatalogAsync`, which passes the chosen folder straight to `IndexFoldersAsync`.
EXPECTED: Only `light_01.fits` is indexed. Hidden and system folders are passed over, as the comment on the line above this one and the test `IndexFolderAsync_TheRecycleBinIsNotIndexed` (which expects `IndexedCount == 1` with exactly this layout) state, so a deleted frame is not offered to the project again.
ACTUAL: `AttributesToSkip` is not set (default `FileAttributes.None`), so `Directory.EnumerateFiles` also walks into `$RECYCLE.BIN`; `deleted.fits` passes `IsImage` (extension `.fits`), is fingerprinted, and its frame and location rows are committed to catalog.db ΓÇö `IndexedCount` is 2 and the deleted frame re-enters the catalog and is offered as a light or calibration again.
```

## src/Starcross.Core/Catalog/FolderIndexer.cs lines 301-461

Checked: src/Starcross.Core/Catalog/FolderIndexer.cs lines 301-461 @ d1d2e10721d4ae0dae10d6d467680e45de04b928
2026-12-19 14:14, qwen3.8:27b, commit 386524bc, 4.4 min, 3 reported

### Q-92

Status: unchecked

```text
METHOD: MatchesCalibration
LINE: if (light.ExposureSeconds is { } le && cal.ExposureSeconds is { } ce && Math.Abs(le - ce) > 0.5)
INPUT: light frame with ExposureSeconds = 30.0 and a Dark candidate with ExposureSeconds = 29.6, all else equal (same 4144x2822 size, camera "ASI294", binning 1x1, gain 100, offset 50), kind = Dark
EXPECTED: the dark is excluded. Spec 002 defines the dark exposure tolerance as DarkExposureToleranceFraction = 0.01, "the larger of this fraction and 0.1 s" ΓÇö 0.3 s for a 30 s light ΓÇö and spec 034 FR-062 says a dark whose exposure differs MUST NOT be assigned automatically; the difference here is 0.4 s, outside that tolerance
ACTUAL: the fixed 0.5 s tolerance accepts it (0.4 <= 0.5), so a dark whose exposure is off by more than the spec tolerance is reported as a match and auto-added
```

### Q-93

Status: unchecked

```text
METHOD: AutoAddMatchingCalibration
LINE: .Where(item => !removedPaths.Contains(Path.GetFullPath(item.Path)))
INPUT: a project whose Removed list contains the entry "C:/Calib/darks/d1.fit" (forward slashes, as in a hand-edited project file), and matchingCalibrationFiles = [("C:\Calib\darks\d1.fit", Dark)] ΓÇö the same file, with the backslash spelling Windows uses
EXPECTED: the project is returned unchanged: the summary says it "never re-adding files listed in Project.Removed", and both strings name the same file
ACTUAL: only the candidate side is run through Path.GetFullPath (the Removed entries from line 332 are kept as stored); "C:\Calib\darks\d1.fit" is not ordinal-equal to "C:/Calib/darks/d1.fit", so the removed file passes the filter and is re-added to the project
```

### Q-94

Status: unchecked

```text
METHOD: MatchesCalibration
LINE: if (cal.Width != light.Width || cal.Height != light.Height)
INPUT: light: 4144x2822, ChannelCount 3, BayerPattern RGGB, camera "ASI294", gain 100, offset 50, binning 1x1, exposure 30 s; Dark candidate: 4144x2822, ChannelCount 2 (monochrome), no bayer pattern, camera "ASI294", gain 100, offset 50, binning 1x1, exposure 30 s
EXPECTED: no match ΓÇö spec 033 FR-003, which this matcher claims to implement ("per 033 rules"), says matching "MUST require equal sensor dimensions, channel count and mosaic pattern"; a monochrome dark cannot calibrate an RGB mosaic light
ACTUAL: the code compares only Width and Height ΓÇö ChannelCount and BayerPattern are never compared (lines 343-346) ΓÇö so the monochrome dark is reported as a matching calibration for the RGB light
```
