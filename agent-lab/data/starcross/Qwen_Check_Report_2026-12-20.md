# Qwen double check against Floyd, 2026-12-20

Floyd's verdict is taken as right. Only reports both have checked are compared.

## Summary

- Floyd has checked 116 reports: 55 real, 60 not real, 1 duplicate.
- Qwen has checked 80 reports.
- Both have checked 80; they agree on 60 and disagree on 20.
- Of Floyd's real bugs, Qwen found 38 of 43. Of Floyd's not-real reports, Qwen cleared 22 of 36.

## Analysis

A second pass of Qwen is useful as a way to put Floyd's work in order, not as a filter that decides what Floyd skips. Of the 79 reports both have checked (one duplicate left out), Floyd found 43 real. When Qwen's second pass kept a report, Floyd found it real 38 times of 52 (73%); when Qwen dismissed one, Floyd still found it real 5 times of 27 (19%). Skipping everything Qwen dismissed would have saved Floyd 27 of 79 checks, but would have lost 5 of the 43 real bugs (12%). The first pass alone was real 54% of the time in this sample and 48% across all of Floyd's 115 distinct reports. So the evidence favors Floyd looking at the whole first-pass list, Qwen-confirmed reports first, and the dismissed ones afterward if quota allows. Qwen's second pass covered 80 of the 116 reports (it was stopped there on purpose), and the sample was taken in priority order, so these rates are rough.

## All compared reports

| Q | File | Qwen | Floyd | Fix |
|---|---|---|---|---|
| Q-98 | src/Starcross.Cli/Program.Project.cs | NOT REAL | REAL | 755103e4 |
| Q-99 | src/Starcross.Cli/Program.Project.cs | REAL | REAL | 755103e4 |
| Q-100 | src/Starcross.Cli/Program.Project.cs | REAL | NOT REAL | none |
| Q-101 | src/Starcross.Cli/Program.Project.cs | REAL | NOT REAL | none |
| Q-102 | src/Starcross.Cli/Program.Run.cs | NOT REAL | REAL | 0780bdc3 |
| Q-103 | src/Starcross.Cli/Program.Run.cs | REAL | REAL | 9317cbe6 |
| Q-104 | src/Starcross.Cli/Program.cs | REAL | NOT REAL | none |
| Q-105 | src/Starcross.Cli/Program.cs | REAL | REAL | bcd00bec |
| Q-106 | src/Starcross.Cli/Program.cs | NOT REAL | NOT REAL | none |
| Q-107 | src/Starcross.Cli/Program.Export.cs | REAL | REAL | 0584e547 |
| Q-108 | src/Starcross.Cli/Program.Export.cs | NOT REAL | NOT REAL | none |
| Q-109 | src/Starcross.Cli/Program.Export.cs | NOT REAL | NOT REAL | none |
| Q-110 | src/Starcross.Mosaic/MosaicBuilder.cs | REAL | NOT REAL | none |
| Q-111 | src/Starcross.Mosaic/MosaicBuilder.cs | NOT REAL | NOT REAL | none |
| Q-112 | src/Starcross.Cli/Program.Align.cs | NOT REAL | NOT REAL | none |
| Q-113 | src/Starcross.Cli/Program.Align.cs | NOT REAL | NOT REAL | none |
| Q-114 | src/Starcross.Cli/Program.Align.cs | NOT REAL | NOT REAL | none |
| Q-115 | src/Starcross.Cli/Program.Color.cs | REAL | REAL | 7bbcb594 |
| Q-116 | src/Starcross.Cli/Program.Quality.cs | REAL | REAL | fd036ab9 |
| Q-117 | src/Starcross.Cli/Program.Folders.cs | REAL | NOT REAL | none |
| Q-118 | src/Starcross.Sharpen/WaveletSharpener.Run.cs | REAL | REAL | 92d1fe02 |
| Q-119 | src/Starcross.Sharpen/WaveletSharpener.Run.cs | NOT REAL | NOT REAL | none |
| Q-120 | src/Starcross.Cli/Program.Debayer.cs | REAL | REAL | a830b5aa |
| Q-121 | src/Starcross.Cli/Program.Debayer.cs | REAL | REAL | none |
| Q-122 | src/Starcross.Cli/Program.Calibrate.cs | REAL | REAL | e73b02d1 |
| Q-123 | src/Starcross.Cli/Program.Settings.cs | REAL | REAL | 0780bdc3 |
| Q-124 | src/Starcross.Cli/Program.Settings.cs | NOT REAL | NOT REAL | none |
| Q-125 | src/Starcross.Cli/Program.Settings.cs | NOT REAL | NOT REAL | none |
| Q-126 | src/Starcross.Cli/Program.Stretch.cs | REAL | REAL | f28b30d9 |
| Q-127 | src/Starcross.Cli/Program.Stretch.cs | REAL | REAL | d0c36a7f |
| Q-128 | src/Starcross.Pipeline/MosaicPanelRunner.cs | REAL | REAL | 48295454 |
| Q-129 | src/Starcross.Pipeline/MosaicPanelRunner.cs | REAL | REAL | ed6bee00 |
| Q-130 | src/Starcross.Pipeline/MosaicPanelRunner.cs | REAL | REAL | c5d25498 |
| Q-131 | src/Starcross.Cli/Program.Denoise.cs | REAL | REAL | 43fbe4f2 |
| Q-132 | src/Starcross.Cli/Program.Denoise.cs | REAL | REAL | 4e930eb5 |
| Q-133 | src/Starcross.Cli/Program.Asteroid.cs | REAL | REAL | 9b29a0a3 |
| Q-134 | src/Starcross.Cli/Program.Asteroid.cs | REAL | NOT REAL | none |
| Q-135 | src/Starcross.Core/Projects/ProjectEdits.cs | REAL | REAL | a0c84198 |
| Q-136 | src/Starcross.Core/Projects/ProjectEdits.cs | REAL | REAL | aa76f999 |
| Q-137 | src/Starcross.Core/Projects/ProjectEdits.cs | NOT REAL | REAL | b80a2562 |
| Q-138 | src/Starcross.Cli/Program.Backend.cs | REAL | NOT REAL | none |
| Q-139 | src/Starcross.Stretch/StarMaskBuilder.cs | NOT REAL | NOT REAL | none |
| Q-140 | src/Starcross.Cli/Program.Sharpen.cs | REAL | REAL | 77a16c13 |
| Q-144 | src/Starcross.Compute/Reference/GhsPassReference.cs | NOT REAL | REAL | 2b37f1c1 |
| Q-145 | src/Starcross.Cli/Program.Diagnostics.cs | NOT REAL | REAL | 2b8eb0c5 |
| Q-146 | src/Starcross.Mosaic/PanelPairing.cs | NOT REAL | NOT REAL | none |
| Q-147 | src/Starcross.Cli/Program.Normalize.cs | REAL | REAL | 4ba81351 |
| Q-150 | src/Starcross.Pipeline/DiskSpaceEstimate.cs | NOT REAL | NOT REAL | none |
| Q-151 | src/Starcross.Cli/Program.Locate.cs | REAL | REAL | 0c98bf41 |
| Q-152 | src/Starcross.Cli/Program.Locate.cs | REAL | NOT REAL | none |
| Q-153 | src/Starcross.Mosaic/SolvedPlacement.cs | REAL | REAL | e04207eb |
| Q-154 | src/Starcross.Mosaic/SolvedPlacement.cs | REAL | REAL | e04207eb |
| Q-155 | src/Starcross.Mosaic/SolvedPlacement.cs | REAL | NOT REAL | none |
| Q-156 | src/Starcross.Sharpen/AutoUnsharpMask.cs | NOT REAL | NOT REAL | none |
| Q-157 | src/Starcross.Sharpen/AutoUnsharpMask.cs | NOT REAL | NOT REAL | none |
| Q-158 | src/Starcross.Cli/Program.Paths.cs | REAL | NOT REAL | none |
| Q-162 | src/Starcross.Mosaic/PanelStarFinder.cs | NOT REAL | NOT REAL | none |
| Q-165 | src/Starcross.Cli/Program.SettingsSupport.cs | REAL | REAL | c27ce6fa |
| Q-166 | src/Starcross.Cli/Program.SettingsSupport.cs | REAL | REAL | 43fbe4f2 |
| Q-171 | src/Starcross.Quality/Models.cs | REAL | REAL | 82e7d83e |
| Q-174 | src/Starcross.Pipeline/Stages/SharpenStage.cs | REAL | REAL | 213b0677 |
| Q-175 | src/Starcross.Pipeline/Stages/SharpenStage.cs | REAL | REAL | 0babe918 |
| Q-178 | src/Starcross.Mosaic/Models.cs | REAL | REAL | 31768e87 |
| Q-179 | src/Starcross.Pipeline/Stages/DenoiseStage.cs | REAL | REAL | bebcd3e0 |
| Q-180 | src/Starcross.Pipeline/Stages/DenoiseStage.cs | REAL | REAL | 03366a8a |
| Q-181 | src/Starcross.Pipeline/Stages/ColorStage.cs | NOT REAL | NOT REAL | none |
| Q-182 | src/Starcross.Pipeline/Stages/WaveletStage.cs | REAL | REAL | 213b0677 |
| Q-183 | src/Starcross.Pipeline/Stages/WaveletStage.cs | NOT REAL | NOT REAL | none |
| Q-184 | src/Starcross.Sharpen/Manifest/SharpenManifest.cs | REAL | REAL | c099768e |
| Q-185 | src/Starcross.Mosaic/FolderFrameReader.cs | REAL | NOT REAL | none |
| Q-186 | src/Starcross.Mosaic/MosaicManifest.cs | REAL | NOT REAL | none |
| Q-187 | src/Starcross.Mosaic/MosaicManifest.cs | REAL | DUPLICATE | 31768e87 |
| Q-190 | src/Starcross.Sharpen/Manifest/WaveletManifest.cs | REAL | NOT REAL | none |
| Q-191 | src/Starcross.Sharpen/Manifest/WaveletManifest.cs | REAL | NOT REAL | none |
| Q-195 | src/Starcross.Core/Projects/Decisions/CorrectionValues.cs | REAL | REAL | 45312158 |
| Q-196 | src/Starcross.Pipeline/UnsavedCorrectionRestore.cs | REAL | REAL | bf96fa40 |
| Q-197 | src/Starcross.Compute/IStarDetectionCache.cs | NOT REAL | NOT REAL | none |
| Q-198 | src/Starcross.Compute/IStarDetectionCache.cs | NOT REAL | NOT REAL | none |
| Q-199 | src/Starcross.Core/PooledBuffer.cs | NOT REAL | NOT REAL | none |
| Q-202 | src/Starcross.Tone/Adjustments/CurveAdjustment.cs | NOT REAL | NOT REAL | none |

## Analysis in full

**What was compared.** Qwen's first pass (the hunt) produced the reports. Qwen's second pass (`qwen-check`) read each report again, with the code, and said REAL or NOT REAL. Floyd then checked the same reports, reproducing real ones with a failing test. Floyd's verdict is taken as right, as agreed. Qwen's second pass covered 80 of the 116 reports and was stopped there on purpose; this text describes those 80.

**The four cells** (reports both have checked; Q-187, a duplicate of Q-178, is left out):

| | Floyd: real | Floyd: not real |
|---|---|---|
| Qwen second pass: real | 38 | 14 |
| Qwen second pass: not real | 5 | 22 |

**Reading the cells.**
- The first pass alone: Floyd found 43 of these 79 reports real (54%), and 55 of all 115 distinct reports (48%). That is the hit rate if Floyd checks the list in any order.
- Qwen's second pass raises it. Among reports Qwen kept, 73% are real. Among reports Qwen dismissed, 19% are real. The second pass does carry information.
- It is not reliable enough to decide what is skipped. Used as a filter, it saves 34% of Floyd's checks (27 of 79) at the price of 12% of the real bugs (5 of 43). Those five were Q-98, Q-102, Q-137, Q-144 and Q-145: a command that saves a meaningless removal, an old option spelling that overrides the new one, a project that cannot be saved, a dark-pixel brightening error in the CPU reference, and a redaction gap. Each was a real fault a user could meet. No further miss turned up in the 25 reports added since the first count (55 reports).
- Where Qwen goes wrong when it keeps a report (14 cases: Q-100, Q-101, Q-104, Q-110, Q-117, Q-134, Q-138, Q-152, Q-155, Q-158, Q-185, Q-186, Q-190, Q-191): it trusts a .NET behavior that is not true on current .NET (for example `Path.GetFullPath` throwing on `|`, or a catch that already covers a derived exception), or it calls a deliberate design a bug. Six of the 14 are in Mosaic and Sharpen files, the two areas where the fewest reports turned out real (see the rates by area), so Qwen's keep carries less weight there. These false positives cost Floyd a check each but do no harm once Floyd has looked.

**Cost.** Qwen's second pass costs no Claude quota: it ran on the local GPU at about 1.8 minutes per report. Floyd's checks cost Claude quota, about 10,000 to 15,000 tokens a report, plus one full check per set. The weekly figure moved from 91% to 92% over all 116 Floyd checks, and the five-hour figure from 2% to 14%. So the question is whether 34% of that cost is worth 12% of the bugs. With the weekly quota near its limit that can be argued either way; with quota to spare it should not be.

**Recommendation.**
1. Run Qwen's second pass over every first-pass report, since it is free in quota and the GPU is otherwise idle.
2. Have Floyd check Qwen-confirmed reports first. They give about three real bugs for every four checks (73%). Within them, take files in the areas with the highest real rates first.
3. Have Floyd check the dismissed reports afterward, as quota allows. They give about one real bug for every five checks, which is still worth doing for faults of the kind listed above.
4. Do not use Qwen's NOT REAL as a reason to close a report without a Floyd check.

**Limits of the evidence.**
- 79 compared reports is a small sample. With 5 misses out of 43, the true miss rate could plausibly lie anywhere from about 5% to 24%.
- The sample is in priority order, so it leans toward command-line files (`Program.*.cs`), where Floyd's verdicts were quickest. Reports in other areas, such as screens, may behave differently.
- Floyd's verdict is assumed right, as agreed. Two Floyd sets did once give conflicting answers on one question (the order of `--denoise-color` and `--denoise-colour`), which I settled by hand, so Floyd is not infallible.
- Both passes use the same Qwen model, so its blind spots are shared. A second pass by a different model, or a repeat hunt with a different prompt, was not tried and these data say nothing about it.

## Rates by area and priority

Reports that Floyd labeled as real or not real, from question 98 on (115 reports). Duplicates and unchecked reports are left out.

**By source area**

| Area | Checked | Real | Rate |
|---|---|---|---|
| Starcross.Quality | 1 | 1 | 100% |
| Starcross.Pipeline | 13 | 9 | 69% |
| Starcross.Cli | 39 | 23 | 59% |
| Starcross.Core | 11 | 5 | 45% |
| Starcross.App.Core | 25 | 11 | 44% |
| Starcross.Compute | 3 | 1 | 33% |
| Starcross.Mosaic | 10 | 3 | 30% |
| Starcross.Sharpen | 7 | 2 | 29% |
| Starcross.Debayer | 1 | 0 | 0% |
| Starcross.Solve | 2 | 0 | 0% |
| Starcross.Stretch | 1 | 0 | 0% |
| Starcross.Tone | 2 | 0 | 0% |

**By triage priority**

| Priority | Checked | Real | Rate |
|---|---|---|---|
| 1 | 85 | 43 | 51% |
| 3 | 11 | 5 | 45% |
| 2 | 19 | 7 | 37% |

## Disagreements

### Q-98

- Qwen: NOT REAL. The command performs a spec-legitimate (currently no-op) decision — "leave D002 out of L001's group" — and the record is provably inert: the analyzer only drops a file if it is actually in the light's assignment, and groups are re-merged by their assigned files, so the user sees a consistent successful save with an unchanged group rather than anything wrong.
- Floyd: REAL. ACalibrationFileTheGroupDoesNotUseIsRefusedAsARemovalFromThatGroup failed (exit 0, expected 2): an unused flat F002 was saved as a removal for group L001. Now refused with "is not a calibration of the group".
- Fix: 755103e4

### Q-100

- Qwen: REAL. `FolderOfProject` normalizes only with `Path.GetFullPath` (which does not resolve links) and then matches against stored file paths with `FolderPaths.IsInside`, a plain case-insensitive prefix test, so a project file stored as `D:\astro\lights\l1.fits` (the name the user gave when adding, per `FrameScanner`/`AddFiles`) is never matched by the junction name `C:\astro\lights`, and the command answers "is not a folder of the project" — contradicting the program's own convention that a link or junction names the same folder (043 FR-015, `Project.SameFolder` via `FolderPaths.Canonical`).
- Floyd: NOT REAL. The expected behavior cannot come from FolderPaths.Canonical, which resolves a link only at the named folder itself, not a link in an ancestor such as the junction C:\astro. Files are matched by the path the user added them under everywhere (Resolve does the same), so an alias path is consistently unmatched. At most an enhancement.
- Fix: none

### Q-101

- Qwen: REAL. For `temperature`/`offset`, `files` is simply the group's full light list (`_ => [.. lights]`), so the `files.Count > 0` guard that rejects ignoring absent `filters`/`old-flats` warnings can never fire, and `ProjectEdits.Ignore` saves an `IgnoredWarning` covering the whole group with no check that the warning currently exists; afterwards `ProjectAnalyzer.Ignoring` (ProjectAnalyzer.cs:72-79) removes any Temperature or Offset mark the group ever develops, since all its lights are in the ignore set, and neither `status` nor `show` output prints the saved `Ignored` entries, so the suppression is invisible.
- Floyd: NOT REAL. Ignoring temperature or offset for a group in advance is the pinned behavior: ProjectOverrideCliTests.AMarkIsIgnoredForOneGroup ignores temperature for L001 with no warning showing and expects the group's two lights saved.
- Fix: none

### Q-102

- Qwen: NOT REAL. The hidden `--denoise-colour` is a deprecated alias deliberately retained by spec 024 (research.md R8: "hidden aliases"), and the repository's own test `TheOldAndTheNewSpellingOfDenoiseColorTogetherDoNotCrash` exercises exactly this both-typed input and requires the program to accept it without crashing — the alias taking precedence is intended, tested behavior, and the effective value is still printed in the run report, so the user sees the value in use rather than getting a silent surprise.
- Floyd: REAL. With both spellings given, the hidden old option was listed last and won, silently dropping the documented one; the mapper's own rule is that the new spelling wins. The documented option is now listed last.
- Fix: 0780bdc3

### Q-104

- Qwen: REAL. `Path.GetFullPath(output)` at line 257 sits before `Convert`'s try block and throws `ArgumentException` for a path containing a forbidden character (e.g. `|`); no filter on the way up matches it (only `IOException`/`UnauthorizedAccessException` are caught), so it reaches `RunSession`'s general handler, which prints "Starcross stopped because of an unexpected problem," writes a crash report, and exits 1 instead of the contract-promised clean `error:` line with exit code 2.
- Floyd: NOT REAL. On current .NET, Path.GetFullPath does not throw for `|` and the like; a test with `image convert in.fits "out|name.fits"` and another with the illegal character in the input both gave a clean error and no crash report (exit not 0, no "unexpected problem").
- Fix: none

### Q-110

- Qwen: REAL. `Reusable` gates reuse only on `File.Exists(paths.ImageFile)` (MosaicBuilder.cs:90), which a 0-byte-but-present image satisfies, and `MosaicManifest.Matches` (MosaicManifest.cs:69-77) fingerprints only the input panels and settings — the output image's size and readability are never recorded or checked — so `Run` returns `MosaicResult.Reused` for the empty file and the user gets an empty mosaic (stop-after-stack) or a misleading downstream failure, unlike the deleted-image case the tests already cover.
- Floyd: NOT REAL. Reuse trusts a saved output that exists and whose input fingerprints match; no stage in the pipeline verifies output bytes, and the developer's rule is that a local copy once known correct is taken as correct. A damaged file is out of scope for that design.
- Fix: none

### Q-117

- Qwen: REAL. `SourceCopyLoader.Load` opens the existing-but-corrupt `catalog.db` in ReadWriteCreate mode and the resulting `SqliteException` (SQLITE_NOTADB) is not a `ProjectFileException`, so it escapes `FilesReady`'s catch and the inner commands' catches alike, reaching the session catch-all that prints the generic "unexpected problem" message and writes a crash report instead of a one-line error naming the catalog — inconsistent with the program's own handling of every other I/O failure.
- Floyd: NOT REAL. Nothing in the program handles a damaged frame catalog; an unreadable database is reported through the general unexpected-problem handler with a crash report, which is the design for failures outside the command's own checks. It is not specific to this gate.
- Fix: none

### Q-134

- Qwen: REAL. `AstrometryExporter.Export` writes via `File.WriteAllText` (AstrometryExporter.cs:58) with no prior validation of `--output`, so a directory or read-only path throws an `IOException`-family exception (`UnauthorizedAccessException`/`IOException`) that is neither `ArgumentException` nor `InvalidOperationException` and slips past the filter at Program.Asteroid.cs:210 into the session catch-all, which prints the generic "Starcross stopped because of an unexpected problem" and writes a crash report for a routine user mistake — unlike this file's own line 114 and the write paths in Program.Settings.cs:424, Program.Project.cs:457, Program.Color.cs:219, etc., all of which catch `IOException`/`UnauthorizedAccessException` as handled failures.
- Floyd: NOT REAL. A test exporting with --output set to an existing directory gave a clean error and exit 1, no crash report; the exporter already turns that failure into a handled one.
- Fix: none

### Q-137

- Qwen: NOT REAL. A run panel's center is computed in `PanelPlanner.Plan` as `wcs.PixelToSky` evaluated exactly at the WCS tangent point, so it returns the WCS center itself, and both ways a WCS is built (`SolvedPlacement.TryReadWcs`, which enforces `double.IsFinite` on every header number, and the plate-solve path, whose hint is validated finite) guarantee a finite center — a run can only ever report a `null` (unsolved) or finite center, never `double.NaN`.
- Floyd: REAL. ApplyRunPanels stored a NaN or infinite center with Solved=true, and the project file could then not be saved. A non-finite center now leaves the panel unsolved.
- Fix: b80a2562

### Q-138

- Qwen: REAL. `StageInputs.ListLights` throws `FileNotFoundException` when every light is missing (`StageInputs.cs:86`), and since it inherits `FileLoadException`, not `IOException`, the filter at `Program.Backend.cs:143` lets it escape; a project whose lights are all missing can still reach it because `GateOnMissingFiles` deliberately admits the run when the user passes `--allow-missing-files` ("Run without files that are missing"), and the user then gets the "Sstarcross stopped because of an unexpected problem" crash-report path (`Program.Diagnostics.cs:151`) rather than the intended clean "the lights cannot be read" error.
- Floyd: NOT REAL. System.IO.FileNotFoundException derives from IOException, so the existing catch filter in TryPrepareProjectStage already handles it.
- Fix: none

### Q-144

- Qwen: NOT REAL. The reference (`z > 1e-7`, GhsPassReference.cs:90) and shader (`z > 1e-6f`, GhsPassShader.cs:77) genuinely diverge on near-black pixels with luminance 1e-7–1e-6, but both backends emit values (4e-6 vs 6.8e-5) that are pure black in any output — 0 in 8-bit, ~4 LSB in 16-bit in the darkest 0.0001% of the image — so the user sees no visible difference in preview or export.
- Floyd: REAL. The CPU reference used a luminance floor of 1e-7, but the spec (research R2) and the GPU shader use 1e-6. Dark pixels were scaled up to 17x on the CPU. The floor is now 1e-6.
- Fix: 2b37f1c1

### Q-145

- Qwen: NOT REAL. In the described input the name never reaches the bundled session log — the failed-write message is printed to stdout (`PrintExported` uses `Console.WriteLine` at Program.Export.cs:454) while the session log only records stderr (Program.Diagnostics.cs:138 wraps `Console.Error`), and the logged "Command:" line records option names without values — so the bundle is identical in both `--name=X` and `--name X` forms; and even had the message been logged, the Redactor's documented fallback (research R8: "the file-name part of any path ending in an image or `.starcross` extension"; Redactor.cs:66-68) would replace `MyNightSky.png` regardless of registration, so the user sees no wrong thing.
- Floyd: REAL. The parser takes --name=value, but RegisterNames only registered the two-token form, so the name stayed in the support bundle (red: the name was not in the .names file). The --NAME spelling is not an option of the case-sensitive parser, so it needs nothing.
- Fix: 2b8eb0c5

### Q-152

- Qwen: REAL. The missing-directory guard at src/Starcross.Cli/Program.Locate.cs:34-37 runs before the try block (line 41) and calls Path.GetFullPath(directory), which on net10.0 Windows throws ArgumentException for invalid path characters such as * or ? after Directory.Exists has returned false; that uncaught exception is caught by RunSession's generic handler (src/Starcross.Cli/Program.Diagnostics.cs:151-160), which writes a crash report, prints "error: Starcross stopped because of an unexpected problem." and exits 1, instead of the clean stderr refusal with exit code 2 that Refuse (src/Starcross.Cli/Program.Export.cs:473-477) gives for every other bad input.
- Floyd: NOT REAL. Path.GetFullPath on .NET does not reject * or ? in a path, so a directory such as bad*name gets the clean refusal with exit 2; a test of it passed on the unfixed code and was dropped.
- Fix: none

### Q-155

- Qwen: REAL. When exactly one of CRPIX1/CRPIX2 is present the correction at SolvedPlacement.cs:43 is skipped entirely, so a legal header (FITS defaults the missing CRPIX to 1.0) yields a WCS whose tangent point is CRVAL instead of the image center's true sky position, wrong by up to half a frame; ReferenceSkySolver.Solve adopts it with no cross-check against the stars, and the asteroid pipeline then projects detections and persists observations at those wrong sky coordinates.
- Floyd: NOT REAL. The report's expectation is wrong: the FITS default for a missing CRPIXj is 0, not 1, and a header giving one CRPIX without the other is malformed; the code's fallback (both absent or incomplete, center) is a deliberate heuristic covered by WithNoReferencePixelTheReferencePositionIsTheCenterOfTheImage.
- Fix: none

### Q-158

- Qwen: REAL. Nothing in the `project new` path guards a curly brace in the project file name, so `plan.Destination` ("ni{1}ght files") lands in the string that `string.Create` parses as a composite format, and the brace hole with no format arguments throws a `FormatException` at Program.Paths.cs:113 — before the try block — where neither `CopyAndStore`'s copy-exception catches nor `New`'s `ProjectFileException` filter apply, so it reaches `RunSession`'s catch-all as the "unexpected problem" crash report with nothing copied or saved.
- Floyd: NOT REAL. string.Create(provider, $"...") with an interpolated literal binds to the DefaultInterpolatedStringHandler overload, so braces in the destination are never parsed as a format; a test with a project named ni{1}ght and --copy-files passed on the unfixed code and was dropped.
- Fix: none

### Q-185

- Qwen: REAL. `TryReadWcs` builds the pixel-to-sky matrix only from the CDELT diagonals, hard-coding the off-diagonals to 0 and never reading CROTA2, so a CDELT+CROTA2 header returns an unrotated WCS that `TrySolve` uses without plate-solving; `PanelGrouper.Overlap` then measures the mis-oriented (non-square) footprints against the 0.75 threshold and splits genuinely-overlapping folders (or merges mismatches), and the panel center at PanelPlanner.cs:178 is computed from that same unrotated WCS.
- Floyd: NOT REAL. SolvedPlacement.PixelMatrix already builds the matrix from CDELT and CROTA2 (HeaderWcsTests covers CROTA2); the report read an older version of the code.
- Fix: none

### Q-186

- Qwen: REAL. With `JsonSerializerDefaults.Web` (`AllowReadingFromString`), a JSON string in a `long` field (e.g. `"countTime": "yesterday"`) throws `System.FormatException`, which `Load`'s catch filter (MosaicManifest.cs:60) does not include, so it escapes through `Reusable` — called before `Run`'s try block (MosaicBuilder.cs:56) and uncalled in `Plan` — and no caller above it catches it.
- Floyd: NOT REAL. A non-numeric string in a long field makes System.Text.Json throw JsonException, which Load catches. A test with "10 MB" and "yesterday" returned null, so the mosaic is rebuilt; the test was dropped as it exposed no bug.
- Fix: none

### Q-187

- Qwen: REAL. The catalog is a genuine, per-run-varying input to the combine (loaded from `PipelineOptions.Catalog` or `<dataRoot>/catalogs/stars.sccat` via `CatalogSource.For` in `PipelineRunner.PlanPanelsIfNeeded`), and it changes the output — `SolvedPlacement.TrySolve` (SolvedPlacement.cs:82) plate-solves panels lacking header WCS with it, feeding `StartFromWcs` placement when stars don't link all panels (MosaicGeometry.cs:117) and the combined image's attached sky coordinates via `HeadersAgree`/`Write` — yet `MosaicOptions.Fingerprint` (Models.cs:57) omits it, so `MosaicManifest.Matches` (MosaicManifest.cs:71) returns true and the stale catalog-A result is silently reused as `Reused`, with no guard in the caller.
- Floyd: DUPLICATE. Same cause as Q-178 (catalog missing from the settings fingerprint); the catalog A to catalog B case is covered by the same fix and its test.
- Fix: 31768e87

### Q-190

- Qwen: REAL. The stretched-input branch at WaveletSharpener.Run.cs:88-94 calls `DeleteImage` and then `WaveletManifest.Save` → `AtomicFile.Write` → `File.Replace`, and unlike the sibling path at lines 119-128 (which catches `UnauthorizedAccessException`) nothing there or in the stage catches it — a `File.Replace` against a read-only destination throws `UnauthorizedAccessException` (ERROR_ACCESS_DENIED), so after the saved sharpened image is deleted the exception leaks out of the stage (which catches only `SharpenException`) and is only caught by PipelineRunner's generic handler, leaving the run in a failed state with a stale manifest pointing at the deleted image, and every re-run repeats the same failure because `Plan` keeps returning Run (record says Sharpened but the image is missing). The scenario is reachable: `IsStretched` is deterministic per file (STRETCHD card), so the stretched branch with a pre-existing Sharpened manifest requires the input file to have been replaced with a different one — exactly what happens when a caller passes a new stretched input over an old manifest that is locked read-only, and no caller guards against that.
- Floyd: NOT REAL. The user has made the manifest read-only, so the write is refused and the run is reported as failed with the error. The deleted image does not mislead: Plan requires the image file for a non-skipped record, so the next run rebuilds.
- Fix: none

### Q-191

- Qwen: REAL. `new StreamWriter(stream, leaveOpen: true)` (WaveletManifest.cs:61) uses the default UTF-8-with-BOM encoding and the `FileStream` from `AtomicFile.Write` has no encoding guard, so `wavelet.json` is written with an EF BB BF preamble; the app's own `Load` survives only because `File.ReadAllText` strips the BOM, while any strict JSON parser (e.g. Python's `json.loads` on the file text, jq) rejects the file at the first bytes.
- Floyd: NOT REAL. new StreamWriter(stream) writes UTF-8 without a BOM in .NET, so the manifest has no preamble.
- Fix: none

## Checked by Floyd only (Qwen not yet)

Q-141, Q-142, Q-143, Q-148, Q-149, Q-159, Q-160, Q-161, Q-163, Q-164, Q-167, Q-168, Q-169, Q-170, Q-172, Q-173, Q-176, Q-177, Q-188, Q-189, Q-192, Q-193, Q-194, Q-200, Q-201, Q-203, Q-204, Q-205, Q-206, Q-207, Q-208, Q-209, Q-210, Q-211, Q-212, Q-213

## Checked by Qwen only (Floyd not yet)

none
