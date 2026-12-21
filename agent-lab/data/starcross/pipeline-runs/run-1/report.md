# Qwen pipeline

qwen3.8:27b, context 131072. Updated 2026-12-19 21:39. Records: results.jsonl.

Status: finished. Time used 4.2 of 8 h (3.8 h left). Practice items with a result: 21 of 21.

To stop after the current stage: make the file C:\GitProjects\Starcross\dev_tools\qwen-pipeline\run-1\stop

## Stages

| Phase | Stage | Attempts | Median min | Total min | Check min | Outcomes |
|---|---|---|---|---|---|---|
| calibration | verify | 16 | 1.1 | 25.9 | 0.0 | REAL 8, NOT REAL 8 |
| calibration | test | 5 | 4.0 | 18.2 | 3.2 | verified 5 |
| calibration | fix | 5 | 1.9 | 13.7 | 3.3 | verified 5 |
| live | find | 17 | 6.4 | 101.9 | 0.0 | reported 6, no-bug 10, runaway 1 |
| live | verify | 7 | 2.2 | 15.5 | 0.0 | NOT REAL 3, REAL 4 |
| live | test | 5 | 7.8 | 44.6 | 6.0 | verified 4, timeout 1 |
| live | fix | 3 | 4.5 | 13.8 | 4.1 | verified 3 |

## What the model did

| Phase | Stage | Median peak context | Median tool calls | Repeated calls | Refused | Timed out |
|---|---|---|---|---|---|---|
| calibration | verify | 37177 | 16 | 0 | 1 | 0 |
| calibration | test | 54266 | 27 | 1 | 10 | 0 |
| calibration | fix | 26002 | 11 | 1 | 0 | 0 |
| live | find | 72912 | 29 | 0 | 14 | 0 |
| live | verify | 56291 | 29 | 0 | 0 | 0 |
| live | test | 70503 | 37 | 2 | 12 | 1 |
| live | fix | 36568 | 16 | 1 | 10 | 0 |

## Pass rates

- test verified: 9 of 9 (8 at once, 1 on the retry)
- fix verified: 8 of 8 (8 at once, 0 on the retry)
- live reports: 7 double-checked, 4 called REAL
- calibration, real bugs called REAL: 6 of 8
- calibration, false reports called NOT REAL: 6 of 8
- rejected reports tested anyway: 0, of which got a verified test: 0
- practice double checks that disagreed: V-Q44 (said NOT REAL, known REAL), V-Q81 (said REAL, known NOT REAL), V-Q77 (said NOT REAL, known REAL), V-Q90 (said REAL, known NOT REAL)

## Ready for review

New bugs only. Patches are in C:\GitProjects\Starcross\dev_tools\qwen-pipeline\run-1\patches, against the base commit; the fix patch goes on top of the test patch (git apply). Only the named test project was checked, not the whole solution.

- L2: After a run that was allowed to go ahead with missing files, the "Files are missing from…" warning offers no way to locate them, while the identical warning in the project's problems list does.
  - src/Starcross.Pipeline/PipelineRunner.cs, base baaa4e04, double check: REAL
  - test: L2-test-1.patch
  - fix (verified): L2-fix-1.patch
- L5: Clicking the Stop button (or Cancel, or pressing Escape) in the folder-indexing dialog closes the dialog but does not stop the indexing — the enumeration keeps running in the background until it finishes, and the folder is then added to the project as if it had completed.
  - src/Starcross.App/Views/MainWindow.xaml.cs, base ad6a903e, double check: REAL
  - test: L5-test-2.patch
  - fix (verified): L5-fix-1.patch
- L6: When a batched run stops partway, the report for a stage that had finished earlier batches shows no memory line and no per-light detail lines from those finished batches.
  - src/Starcross.Pipeline/PipelineRunner.cs, base ad6a903e, double check: REAL
  - test: L6-test-1.patch
  - fix (verified): L6-fix-1.patch
- L7: After importing a star catalog, the refresh that is supposed to apply sky coordinates to existing pixel-only asteroid results never succeeds, and the saved manifest's failure reason is overwritten with a false one
  - src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs, base ad6a903e, double check: REAL
  - test: L7-test-1.patch
  - fix: not tried yet

## Practice patches (known bugs, not for commit)

- F-Q44: ChooseTracks
  - src/Starcross.Asteroid/Detection/TrackletLinker.cs, base 56cfa02c, compare with fix commit 8d90cda4
  - test: F-Q44-test-1.patch
  - fix (verified): F-Q44-fix-1.patch
- F-Q59: Plan
  - src/Starcross.Debayer/Debayerer.cs, base a10bde24, compare with fix commit ab5fb98a
  - test: F-Q59-test-1.patch
  - fix (verified): F-Q59-fix-1.patch
- F-Q83: Combine
  - src/Starcross.Stack/Stacker.cs, base e9fb1d39, compare with fix commit 59b8effd
  - test: F-Q83-test-1.patch
  - fix (verified): F-Q83-fix-1.patch
- F-Q88: BuildRunCommand
  - src/Starcross.Cli/Program.Run.cs, base a43d420a, compare with fix commit 9e6119aa
  - test: F-Q88-test-1.patch
  - fix (verified): F-Q88-fix-1.patch
- F-Q3: Reveal
  - src/Starcross.App.Core/ShellViewModel.cs, base a047c958, compare with fix commit 6ea75f72
  - test: F-Q3-test-1.patch
  - fix (verified): F-Q3-fix-1.patch

## Called REAL, without a verified test

