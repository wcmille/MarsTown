# Qwen: estimated and actual times

Picard adds the estimate before a Qwen task starts and the actual when it ends. Times are wall-clock minutes. An estimate is never changed afterwards; a task with no estimate shows none.

| Date | Task | Estimate | Actual | Note |
|---|---|---|---|---|
| 2026-12-19 | Bug hunt over changed files, `qwen3.8:27b` | 8 h limit | 8 h | 81 runs, 94 reports, about 6 min a run. Time-bound, so not a real estimate |
| 2026-12-19 | Old instructions, six parts | 35 | 38 | Half of the 70 estimated for both sets |
| 2026-12-19 | New instructions, six parts | 35 | 70 | Includes waiting for GPU tests; 46 min of model runs |
| 2026-12-19 | Rerun of 7 "Not checked" parts, 200 lines | 35 | not started | Moved to after the four-stage run |
| 2026-12-19 | Four-stage trial, one real bug | 30 | 83 | Two trials (33 and 50): the first found two faults in the scripts |
| 2026-12-19 | Four-stage experiment, `qwen3.8:27b` | 8 h limit | 4 h 12 min, stopped by the developer | 17:27 to 21:39: calibration 64 min of stages, live 186 min. Sonnet review of 5 bugs took 15 min more |
| 2026-12-19 | Boundary value analysis, first 5 seed tests, `qwen3.8:27b` | 40 | 14 for batch 1, then paused | 5 to 10 min a batch that passes, 15 to 20 with a fix |
| 2026-12-19 | Boundary value analysis, seed 1 again with the narrow prompt | 10 | 8 | 20 if a row fails and gets fixed |
| 2026-12-19 | Boundary value analysis, one-hour run from seed 2 | 60 limit | 60 | A stage started before the limit finishes, up to 15 min over |
| 2026-12-20 | Bug hunt over low-coverage files (under 60% branch, no GPU or window code), churn order, `qwen3.8:27b` | 8 h limit (all 124 parts about 12 h) | 10 h 26 min | 03:48 to 14:14: all 106 files in 121 runs, 119 reports counting the first runs before the restart |
| 2026-12-20 | The same hunt, restarted to cover all 124 parts | 12 h | 10 h 26 min | Started 03:48, finished 14:14; about 5 min a run, 48 of 121 runs reported nothing |
| 2026-12-20 | Double check of the 116 unchecked reports in the 2026-12-20 findings, `qwen3.8:27b` (`tools/qwen-check.ps1`, verdict only) | 8 h (116 reports at about 4 min) | 2 h 24 min | Started 15:29; stopped with the stop file at 17:53 after 80 of 116 reports (about 1.8 min a report); ran beside Floyds, which use no GPU |
