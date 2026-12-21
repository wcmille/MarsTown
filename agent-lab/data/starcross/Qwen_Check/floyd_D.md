## Q-102
VERDICT: REAL
FIXED: 0780bdc3
REASON: With both spellings given, the hidden old option was listed last and won, silently dropping the documented one; the mapper's own rule is that the new spelling wins. The documented option is now listed last.

## Q-103
VERDICT: REAL
FIXED: 9317cbe6
REASON: CpuEstimator timed stages even when a missing earlier result made PipelineRunner refuse the run. It now reports that no estimate can be made because the stage has no saved result.

## Q-115
VERDICT: REAL
FIXED: 7bbcb594
REASON: A monochrome skip measures nothing, which looked the same as a reused result, so the report said "the saved result was reused". The wording now depends on the result (Reused or not).

## Q-116
VERDICT: REAL
FIXED: fd036ab9
REASON: The CLI disambiguated the light but QualityMarks.Set kept only the file name, so the mark applied to every light with that name. `quality mark` now saves the folder-qualified name, which LightMarks already resolves to one light at run time.

## Q-117
VERDICT: NOT REAL
FIXED: none
REASON: Nothing in the program handles a damaged frame catalog; an unreadable database is reported through the general unexpected-problem handler with a crash report, which is the design for failures outside the command's own checks. It is not specific to this gate.

## Q-120
VERDICT: REAL
FIXED: none
REASON: By reading: when the saved debayer record no longer matches the correction, AlreadyDebayered returns null, the input carries no Correction, UnsavedCorrectionRestore.IsNeeded is false and the uncorrected calibrated light is debayered silently (StageInputs.cs line ~355 warns only if a corrected file exists). Not reproduced or fixed: the needed fixture is large and the test runs were blocked (see the report).

## Q-121
VERDICT: REAL
FIXED: none
REASON: Reused results are built with NonFiniteCount 0, so the line states a false count. A fix (print the count only for Processed lights) and a failing-then-passing test are in the working tree of this worktree, uncommitted, because the green run was blocked.

## Q-122
VERDICT: REAL
FIXED: none
REASON: PrintCalibrationMasterType counts excluded frames over the whole frame type, so every master of that type prints the same count. Not fixed: a per-master split needs the master to carry its frames, and test runs were blocked.

## Q-123
VERDICT: REAL
FIXED: 0780bdc3
REASON: SetProject stored the value under the typed key "denoise.colour", which the resolver ignores. It now stores it under the canonical key.

## Q-124
VERDICT: NOT REAL
FIXED: none
REASON: PreferenceEditor.SetDefault looks the key up with SettingCatalog.Find, which does not know "denoise.colour", so it throws "no preference or default" and no default is ever saved under that spelling.

## Q-125
VERDICT: NOT REAL
FIXED: none
REASON: A read-only project file gave exit 1 and no "lights cannot be read" message in a test I wrote: ProjectFile.Save wraps the failure in ProjectFileException, which SaveProject reports as "error: ...". The test was dropped because it did not expose a bug.
