# Qwen pipeline

qwen3.8:27b, context 131072. Updated 2026-12-19 16:34. Records: results.jsonl.
To stop after the current stage: make the file C:\GitProjects\Starcross\dev_tools\qwen-pipeline\trial\stop

## Stages

| Phase | Stage | Attempts | Median min | Total min | Check min | Median peak context | Median tool calls | Repeated calls | Refused | Timed out | Outcomes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| calibration | verify | 1 | 1.5 | 1.5 | 0.0 | 51505 | 22 | 0 | 0 | 0 | REAL 1 |
| calibration | test | 1 | 12.0 | 12.0 | 0.0 | 111574 | 75 | 1 | 10 | 0 | error 1 |
| live | find | 2 | 9.2 | 18.5 | 0.0 | 100631 | 53 | 0 | 1 | 0 | error 1, reported 1 |

## Pass rates

- test verified: 0 of 0 (0 at once, 0 on the retry)
- fix verified: 0 of 0 (0 at once, 0 on the retry)
- live reports: 0 double-checked, 0 called REAL
- calibration, real bugs called REAL: 1 of 1
- calibration, false reports called NOT REAL: 0 of 0
- rejected reports tested anyway: 0, of which got a verified test: 0

## Ready for review

Patches are against the base commit; the fix patch goes on top of the test patch (git apply). Only the named test project was checked, not the whole solution.


## Called REAL, without a verified test


## Errors (tried again on resume)

- F-Q44 test: API Error: Claude's response exceeded the 128000 output token maximum. To configure this behavior, set the CLAUDE_CODE_MAX_OUTPUT_TOKENS environment variable.
- src/Starcross.App/Views/MainWindow.xaml.cs lines 1-300 find: API Error: 500 no user query found in messages. This is a server-side issue, usually temporary — try again in a moment. If it persists, check your inference gateway (localhost:11434).
