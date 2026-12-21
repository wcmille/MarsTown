# Qwen pipeline

qwen3.8:27b, context 131072. Updated 2026-12-19 17:27. Records: results.jsonl.
To stop after the current stage: make the file C:\GitProjects\Starcross\dev_tools\qwen-pipeline\trial2\stop

## Stages

| Phase | Stage | Attempts | Median min | Total min | Check min | Median peak context | Median tool calls | Repeated calls | Refused | Timed out | Outcomes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| calibration | verify | 1 | 2.1 | 2.1 | 0.0 | 63961 | 28 | 0 | 0 | 0 | REAL 1 |
| calibration | test | 1 | 4.2 | 4.2 | 0.4 | 53854 | 23 | 0 | 1 | 0 | verified 1 |
| calibration | fix | 1 | 2.5 | 2.5 | 0.4 | 31711 | 12 | 0 | 0 | 0 | verified 1 |
| live | find | 2 | 5.0 | 10.0 | 0.0 | 54686 | 24 | 0 | 1 | 0 | no-bug 1, reported 1 |
| live | verify | 1 | 1.7 | 1.7 | 0.0 | 42930 | 21 | 0 | 0 | 0 | REAL 1 |
| live | test | 1 | 4.9 | 4.9 | 1.4 | 52296 | 28 | 0 | 1 | 0 | verified 1 |
| live | fix | 2 | 10.2 | 20.4 | 3.3 | 77633 | 36 | 1 | 1 | 1 | tests-failed 1, timeout 1 |

## Pass rates

- test verified: 2 of 2 (2 at once, 0 on the retry)
- fix verified: 1 of 2 (1 at once, 0 on the retry)
- live reports: 1 double-checked, 1 called REAL
- calibration, real bugs called REAL: 1 of 1
- calibration, false reports called NOT REAL: 0 of 0
- rejected reports tested anyway: 0, of which got a verified test: 0

## Ready for review

Patches are against the base commit; the fix patch goes on top of the test patch (git apply). Only the named test project was checked, not the whole solution.

- F-Q44 (calibration) src/Starcross.Asteroid/Detection/TrackletLinker.cs, base 56cfa02c, compare with fix commit 8d90cda4
  - test: C:\GitProjects\Starcross\dev_tools\qwen-pipeline\trial2\patches\F-Q44-test-1.patch
  - fix (verified): C:\GitProjects\Starcross\dev_tools\qwen-pipeline\trial2\patches\F-Q44-fix-1.patch
- L1 (live) src/Starcross.Pipeline/PipelineRunner.cs, base b0237d72, double check: REAL
  - test: C:\GitProjects\Starcross\dev_tools\qwen-pipeline\trial2\patches\L1-test-1.patch
  - fix: not verified (timeout) C:\GitProjects\Starcross\dev_tools\qwen-pipeline\trial2\patches\L1-fix-2.patch

## Called REAL, without a verified test

