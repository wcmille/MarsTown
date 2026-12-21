# Qwen experiment plan: find a bug, write a failing test, nothing more

Drafted 2026-12-20. Nothing here has been run. The metrics figures come from `dev_tools/hotspots.md` and `dev_tools/tests.md` as they stood at "Run 2026-12-20 03:21, commit `840018cf`", with fast-suite coverage measured 2026-12-20 02:56. Both reports are being refreshed, so the file list in section 3 is to be re-derived from the new reports before the run.

## 1. Purpose and the three questions

The old pipeline (`tools/qwen-pipeline.ps1`) has four stages: find, double check (verify), failing test, fix. This experiment keeps find and the failing test, and removes the double check and the fix. The model reads a source file, reports a bug, and writes one test that fails on an assertion. A human or Floyd decides what happens next.

1. Does it keep the GPU busy? The old four-stage run had stages that ran checks on the CPU; the new one has fewer stage types and no calibration phase.
2. Does a failing test written by Qwen help Floyd? Measured as tokens, time and success per fix, with and without the test.
3. Can the project keep improving its quality in a loop? Hunt, test, Floyd fix, refresh metrics, repeat, and see whether the numbers move.

## 2. Design

### The mode

A new switch `-FindAndTest` on `tools/qwen-pipeline.ps1`, plus a `-Files` list (ordered, like `qwen-hunt.ps1 -Files`). Without the switch the script behaves as today. With it, each part of a file goes through:

1. find (`Invoke-Stage ... 'find'`, which calls `Invoke-Find` and so `qwen-hunt.ps1` for one part);
2. for every reported finding, the test stage, with a limited retry;
3. nothing else. No `verify` record, no `fix` record, no every-fourth-rejected rule.

### Code that changes in `tools/qwen-pipeline.ps1`

| Where | Change |
|---|---|
| `param(...)` | Add `[switch]$FindAndTest` and `[string[]]$Files`. |
| Header comment | Describe the mode. |
| `Invoke-TestAndFix` | Split. New `Invoke-TestStage($Item, $SanBase, $Notes)` holds the first half (prompt, attempt 1, retry) and returns the last test record or `$null` when the run is to end. `Invoke-TestAndFix` calls it and then runs the fix half unchanged. Old behavior stays identical, so the existing Pester tests stay valid. |
| Retry rule inside `Invoke-TestStage` | In `-FindAndTest` mode retry once only after `build-failed`, `format-failed`, `not-assertion`, `no-new-test`, `src-changed`, `other-tests-failed`, `no-change` or `timeout`. After `test-passes` there is no retry: without the double check, a passing test is the best sign that the report was false, and a retry costs about 10 minutes. Outcome `gpu-test` also gets no retry. |
| `Invoke-LivePhase` | When `$FindAndTest`: skip `Invoke-Verify`; call `Invoke-TestStage $item $san ''` for every finding; use `Get-Parts` with `$Files`. |
| `Get-Parts` | With `$Files`, return the parts of those files in the given order, and do not push already-checked parts to the end (the file list already says what to do). The hunt's "Checked:" test is still scoped to the pipeline's own `work\find.md` because `Invoke-Find` passes `-LogPath`, so a part found on an earlier day is found again. |
| `Invoke-CalibrationPhase` call at the bottom | Not called when `$FindAndTest`. |
| `Invoke-Stage` record | Add `end` (ISO time when the model run ended), `check_start` (when `Test-NewTest` began) and `gpu_wait_minutes` (time spent in `Wait-Gpu`; today that waiting is not recorded anywhere). These let a GPU sample file be joined to stages. |
| `Write-Report` | In the mode: no "fix verified" pass-rate line and no calibration or double-check lines; "Ready for review" lists each verified test with its summary, file, base, patch name and the empty "Floyd:" status; "Called REAL, without a verified test" becomes "Reports without a verified test" and lists every report whose test did not verify, with the outcome (`test-passes` is marked "likely not real"). Also print a line per outcome of the test stage and the share of reports with a verified test. |
| `Get-ReviewLines` | Skip the "fix:" lines when `$FindAndTest`. |

Not changed: `Test-NewTest` (it already rejects a test that changes `src/`, does not build or format, throws instead of asserting, touches the GPU, or passes), `Get-Baseline`, `New-TempCommit`, `Remove-Runs`, `Measure-Log`, the stop file, `Test-Continue` and `Wait-Gpu` (a GPU test in any worktree still pauses the run, and the pause is not counted in the hours).

### Calibration: skip it

The calibration phase (21 practice items; 64 minutes of stages in the 2026-12-19 run) mainly measured the double check, which is now gone. Its test-stage items passed 5 of 5 and the judging code in `Test-NewTest` is covered by Pester tests. Skipping saves up to 2 hours (`-CalibrationHours`). Recommendation: skip, and rely on the Pester tests.

### Test-first work: Pester tests to add to `tools/qwen-pipeline.Tests.ps1` (Pester 3, written before the code and seen to fail)

The fake runner and fake check stay as they are.

1. `-FindAndTest` never runs the verify or fix stages: `calls.txt` has no `verify|` or `fix|` line and `results.jsonl` has no such stage.
2. `-FindAndTest` does not run calibration even when the calibration file has entries.
3. Every finding gets a test, also with `FAKE_VERDICT = 'NOT REAL'` (which must have no effect).
4. `-Files` order is followed, and a part that an earlier run logged is found again.
5. Retry: `FAKE_CHECK = compile` gives two attempts with feedback in the second prompt; `FAKE_CHECK = passes` gives one attempt only; never more than two.
6. The report lists verified tests with no "fix:" line, lists unverified reports apart, and has no "fix verified: 0 of 0" line.
7. Records carry `end`, `check_start` and `gpu_wait_minutes`; `gpu_wait_minutes` is above 0 when a `.gpu.lock` was held for a poll.
8. The stop file, `-Hours` and resume behave as in the default mode (one test each, reusing the existing patterns).
9. Without the switch, a full four-stage run is unchanged (the existing tests cover this; run them all).

## 3. File selection

### Rule

From `hotspots.md` (measured files, fast-suite figures) pick a file when all of these hold:

- branch coverage under 60%;
- churn (lines changed over history) at least 200, the report's own "churn>=200" flag;
- not under `src/Starcross.Compute.Gpu/` and not under `src/Starcross.App/` (GPU and window code; the earlier low-coverage hunt left them out and a test for them cannot be written without the GPU or a window).

Order by `score = churn x (100 - br%) / 100`, then move to the end, in this order of priority (the developer's decision, 2026-12-20): first the files that already have reports in `docs/Qwen_Triage.md` (the file is named in a Triage row), then, within each group, the areas with the lowest real-bug rate in `docs/Qwen_Check/priors.md`. Files with no Triage report come first, so the early hours go to code nobody has hunted. The refreshed report may contain more qualifying files below its top 40; the same rule applies to them. Most of the 18 candidates below are in Triage, so the new order has to be derived from the refreshed report and Triage together before the run.

### Candidates found in the 2026-12-20 top 40 (18 files; the top 40 holds no other file that qualifies)

| # | File | Churn | Branch % | LOC | Parts of 300 lines | Area real rate (priors) |
|---|---|---|---|---|---|---|
| 1 | `src/Starcross.Cli/Program.Project.cs` | 1267 | 0 | 992 | 4 | Cli 59% (23 of 39) |
| 2 | `src/Starcross.Cli/Program.Run.cs` | 1223 | 0 | 582 | 2 | Cli |
| 3 | `src/Starcross.Cli/Program.cs` | 977 | 0 | 346 | 2 | Cli |
| 4 | `src/Starcross.Cli/Program.Stack.cs` | 863 | 0 | 272 | 1 | Cli |
| 5 | `src/Starcross.Cli/Program.Export.cs` | 861 | 0 | 546 | 2 | Cli |
| 6 | `src/Starcross.Cli/Program.Color.cs` | 599 | 0 | 302 | 2 | Cli |
| 7 | `src/Starcross.Cli/Program.Quality.cs` | 554 | 0 | 273 | 1 | Cli |
| 8 | `src/Starcross.Cli/Program.Histogram.cs` | 494 | 0 | 327 | 2 | Cli |
| 9 | `src/Starcross.Cli/Program.Calibrate.cs` | 492 | 0 | 201 | 1 | Cli |
| 10 | `src/Starcross.Cli/Program.Settings.cs` | 481 | 0 | 430 | 2 | Cli |
| 11 | `src/Starcross.Cli/Program.Solve.cs` | 423 | 0 | 306 | 2 | Cli |
| 12 | `src/Starcross.Pipeline/CpuEstimator.cs` | 447 | 10 | 396 | 2 | Pipeline 69% (9 of 13) |
| 13 | `src/Starcross.Pipeline/MosaicPanelRunner.cs` | 455 | 16 | 319 | 2 | Pipeline |
| 14 | `src/Starcross.Cli/Program.Adjust.cs` | 374 | 0 | 349 | 2 | Cli |
| 15 | `src/Starcross.Cli/Program.Backend.cs` | 346 | 0 | 297 | 1 | Cli |
| 16 | `src/Starcross.Cli/Program.Diagnostics.cs` | 256 | 0 | 253 | 1 | Cli |
| 17 | `src/Starcross.Mosaic/MosaicBuilder.cs` | 777 | 5 | 564 | 2 | Mosaic 30% (3 of 10), last |
| 18 | `src/Starcross.Mosaic/PanelPairing.cs` | 248 | 2 | 245 | 1 | Mosaic, last |

The score order puts `MosaicBuilder.cs` (score 738) in sixth place; it is moved to 17 because Mosaic has the lowest rate among the areas with candidates (Compute, Sharpen and Solve rates are also low but those files are excluded or not candidates). The rates rest on 10 or fewer checked reports for Mosaic, so this is a weak reason; it only sets the order. The two remaining slots of a list of 20 come from the refreshed report. `tests.md` agrees on the low end: its lowest-coverage table lists the same Cli, Mosaic and window files.

Cautions: coverage here is fast-suite only (`hotspots.md` says 1007 of 1007 files have no full-suite figure), so a Cli file at 0% may be reached by a slow test. Almost all these files were already hunted in the 2026-12-20 low-coverage run and 116 of its reports were triaged by Floyd (see risks).

## 4. What to measure and how

### (a) GPU utilization

- Sampler: a separate process that Picard starts before the run and stops after it, by the process id it got from `Start-Process -PassThru`, and no other process: `nvidia-smi --query-gpu=timestamp,utilization.gpu,memory.used,power.draw --format=csv -l 5 -f <Out>\gpu.csv`. It only reads the driver; it puts no work on the card, but the developer's permission rule says to ask before anything GPU-related, so the plan asks (open question 6). Interval 5 seconds: the shortest stage that matters is minutes long.
- Idle baseline: 1 minute of samples before the run with the model unloaded and nothing else using the card, to set what "idle" reads.
- Busy sample: `utilization.gpu` of at least 30% (decode reads weights from memory and can show 40% to 90%; the exact threshold is set from the baseline and the first stage, and written in the result). Memory in use alone does not count: the model stays loaded for minutes after a run (Qwen notes 2026-12-20).
- Numbers to report: (1) share of busy samples from the first stage start to the last stage end; (2) the same inside model runs, between `start` and `start + minutes`, and in the check windows, from `check_start`; (3) the longest runs of idle samples and what was happening (join on the `start`, `end`, `check_start` fields added above); (4) `gpu_wait_minutes` and the time other GPU tests held the card; (5) the same figures from the old run when possible: its `results.jsonl` has stage `start` and `minutes`, but no samples exist, so only the stage-versus-check split can be compared.
- Old pipeline's known gaps: in `run-1` (2026-12-19) live stage time was 175.8 model minutes plus 10.1 minutes of `check.ps1` after test and fix stages, and the first 64.3 minutes of calibration had 6.5 check minutes. The whole run was 252 minutes against 250.2 recorded stage and check minutes, so the script's own overhead is under 1%. Unrecorded GPU idle time therefore sits inside the stages (the model calling `check.ps1` for builds and tests, which runs on the CPU, and prompt processing) and in `Get-Baseline` builds, which are not counted in any record. The new mode removes the fix stage's check and the verify stage, and keeps the test stage's check.
- "Kept busy" target, set before the run: at least 80% busy samples across the run; below 60% counts as not kept busy. Both numbers are a judgment, not measured, and the report shows the raw distribution too.

### (b) Do failing tests help Floyd

Floyd today receives a report and writes the test himself, then fixes it. The comparison:

- Pool: reports from this run with a verified failing test (about 9 of 23 expected: priors give 48% real, and the 12-19 run verified 4 of 5 tests for REAL-called reports; a test verified for a false report is possible and is itself a result). Drop any report that duplicates an entry in `docs/Qwen_Triage.md` (same file and method).
- Arms: A gets the report and Qwen's test patch applied on Floyd's branch, told "this test fails; make it pass, then check it tests the right thing". B gets only the report, as now. Both arms come from the same pool, so evidence quality is equal and only the test differs. Assign by a fixed random order list written before the run, balanced by area (Cli versus other).
- Per report, record: Floyd's tokens (from the agent's usage), minutes, verdict (real, not real, duplicate), fix committed or not, number of test runs, whether Floyd rewrote or dropped Qwen's test (A only), and whether the test was wrong (A only).
- Compare: median tokens per committed fix and fix rate, arm A versus B.
- Sample size: about 5 and 5. That detects only a very large effect (for example half the tokens, with the spread seen between Floyd's reports). It will not give a significance figure and the report will not claim one; it gives a per-report table, medians, and one honest sentence on direction. To get 15 per arm, the run would need about 60 reports, which is about 3 times this experiment. A second signal needs no sample: Floyd's real rate for reports that have a verified test versus those with a test that passed or never verified (the test as a filter).

### (c) Continuous improvement

One round of the loop:

1. Metrics refresh (developer's request; `dev_tools` run) and the file rule from section 3 picks the files.
2. Qwen: `qwen-pipeline.ps1 -FindAndTest` over the list (about 7 hours, overnight).
3. Picard dedupes the reports against `docs/Qwen_Triage.md` and writes the failing-test list; the failing tests stay as patches in the output folder, never on `main`.
4. Floyd takes the reports (arm A or B in the first round) and fixes test-first, so the test lands with the fix. No GPU.
5. Merge by Picard as usual, then back to step 1 with refreshed metrics.

Per round, one row in a table in a new `docs/Qwen_Rounds.md`:

| Number | Source |
|---|---|
| Parts hunted, reports found, reports new after dedupe | `results.jsonl`, Triage |
| Verified failing tests | report.md |
| Real-bug rate (Floyd real / checked), against 48% for the 115 earlier reports | Triage |
| Fixes committed, tests added | git log |
| Branch coverage of the chosen files, before and after | `hotspots.md` of the next refresh |
| Churn of the chosen files in the next 2 weeks (commits per file) | `git log` as in `Get-Parts` |
| GPU busy share, Floyd tokens per fix | (a), (b) |

Signs it works: coverage of chosen files rises each round, and the real-bug rate for the same files falls. Stop when the real-bug rate falls under 25% for two rounds, or no real bug is found in a round.

## 5. Time estimate and limit

Past actuals (`docs/Qwen_Timing.md`, `dev_tools/qwen-pipeline/run-1/report.md`):

- find: 5 minutes a run in the 2026-12-20 hunt (121 runs, 10 h 26 min, 119 reports, so about 1 report a run); 6.0 minutes in `run-1` (101.9 min over 17 runs). Use 5.5.
- test: `run-1` live, 5 attempts, 44.6 model minutes plus 6.0 check minutes, so 10.1 a test attempt including one 15-minute timeout; median 7.8 plus about 1.2 for the check.

For the first 12 files of the order in section 3 without Mosaic (files 1 to 12, 23 parts), about 23 reports:

- find: 23 x 5.5 = 126.5 min
- test, first attempt: 23 x 10 = 230 min
- retries: about 5 (no retry for a passing test) x 10 = 50 min
- total 406 min, about 6.8 hours.

All 18 files (32 parts): 32 x 5.5 = 176; 32 x 10 = 320; about 7 retries x 10 = 70; total 566 min, about 9.4 hours, which is why the first run is cut at 12 files.

Proposal for `docs/Qwen_Timing.md`: estimate 7 h, limit 8 h (`-Hours 8`, the script's default; it stops starting stages after 8 hours and a stage under way finishes, up to 15 minutes over). The remaining files carry over to round 2. Picard adds the row before the run and the actual after, and writes `docs/Qwen_Notes_<date>.md`.

Run command (for Picard; description begins `Qwen:`): `powershell -NoProfile -File tools/qwen-pipeline.ps1 -Harness claude -FindAndTest -Hours 8 -Files <list>`.

## 6. Risks and open questions

1. Repeat finds. Most of these files were hunted on 2026-12-20, so many reports will repeat entries Floyd already triaged. Decided by the developer: files already in Triage go last in the order, not out of the run. Still dedupe the reports by file and method against `docs/Qwen_Triage.md` and count only new reports in the real-bug rate. The first round then also shows how many old reports Qwen finds again (a recall figure). Alternative: only files whose earlier hunt gave 0 or 1 reports; that saves time but changes the selection rule.
2. Coverage figures are fast-suite only, so some "0%" Cli files may be covered by slow tests. Recommendation: re-read the refreshed reports first and check the date and the flag line before picking files.
3. No double check means false reports reach the test stage (about half of them, from the priors) and each costs about 10 minutes. Recommendation: accept, no retry after `test-passes`, and report the passing-test share as the cost of dropping the check.
4. A failing test can be wrong (it encodes an incorrect expectation) and mislead Floyd. Recommendation: Floyd's brief for arm A says to verify the test against the report first, and the wrong-test rate is recorded.
5. The failing tests must stay off `main` (a red test breaks the suite). Recommendation: keep them as patches in the output folder; Floyd applies one on his own branch and commits it with the fix.
6. Permission for the GPU sampler and the run. `nvidia-smi` only reads the driver, but the project rule is to ask first. Recommendation: ask once for both the sampler and the Qwen run, and stop the sampler by process id.
7. Arm sizes are about 5 and 5, which cannot show a small effect. Recommendation: run the comparison as written, report it as descriptive, and add rounds if the direction is unclear rather than lengthening round 1.
8. A hunt runs beside Floyd, and Floyd's `dotnet` builds take CPU. Floyd's non-GPU tests do not hold `.gpu.lock`, so they do not pause Qwen, but they can slow the check windows and bias the GPU idle share. Recommendation: note in the report which hours Floyd was running; do not stop him.
9. Order of the hours: should the run be cut at 12 files or run all 18 with a longer limit? Recommendation: 12 files, limit 8 h, because 9.4 h is not a brief experiment.
10. Mosaic last is based on 10 checked reports. Recommendation: use it only as the order, and drop it in round 2 if the new data disagrees.
