# Qwen notes, 2026-12-20 (Picard)

Part of the Qwen Bug Hunt; moved here from Starcross `docs/` on 2026-12-21 (see `../../README.md`, Moved from Starcross).

## qwen3.8:27b

### Runs

| Task | Time | Outcome |
|---|---|---|
| Bug hunt over 106 files under 60% fast branch coverage, highest churn first (`-Files`) | 10 h 26 min, 03:48 to 14:14 | All files covered in 121 runs; 73 runs reported something, 48 nothing. No run failed. 119 reports in `docs/Qwen_Findings_2026-12-20.md` with the runs before the restart |

About 5 minutes a run, as in the 2026-12-19 hunt over changed files.

### Checked so far

The first three reports (Q-95 to Q-97), by Floyd and Picard: all three true, all three fixed. The rest are unchecked.

### Friction

- The reports quote code as it is, old British option names included, so the findings files are left out of the
  American English test.
- The full check ran on the same machine during the hunt without failing its timing tests; an agent's earlier check failed one
  (`MemoryFootprintTests`, passed alone).

### Double check (second pass) of the 116 unchecked reports

`tools/qwen-check.ps1`, `qwen3.8:27b`, started 15:29, verdict only (REAL or NOT REAL) for each report, in the order of the findings
file, about 1.8 minutes a report. It ran beside the Floyd sets, which used no GPU. The developer had it stopped with the stop file
at 17:47; it finished its report and ended at 17:53 (2 h 24 min), with 80 of the 116 reports done and none failed or unparsed. The
other 36 reports were not checked by Qwen (they can be run later with the same command). The comparison
with Floyd is in `docs/Qwen_Check_Report_2026-12-20.md`. On the 79 reports both have checked, Qwen's keeps were real 73% of the time
and its dismissals 19%.

- Friction: the model stayed loaded in the GPU (about 28 GB) for several minutes after the run ended, until Ollama unloaded it.

## Find-and-test experiment (19:45 to 23:39)

`agent-lab/scripts/qwen-pipeline.ps1 -FindAndTest`, `qwen3.8:27b`, 14 files in 22 parts: a bug hunt, then one failing test for
each report, with no double check and no fix. Records, logs and test patches are in MarsTown,
`agent-lab/data/starcross/pipeline-runs/find-and-test-1/`.

| Stage | Result | Attempts | Minutes |
|---|---|---|---|
| Find | bug reported | 10 | 53 |
| Find | no bug | 10 | 67 |
| Find | context full (API error 500) | 2 | 24 |
| Find | ran nothing (script fault, fixed during the run) | 2 | 2 |
| Test | verified failing test | 10 | 56 |
| Test | timed out | 1 | 15 |
| Test | output limit exceeded | 1 | 9 |

- 11 reports, 10 with a verified failing test (9 at once, 1 on the retry), none whose test passed. "Verified" means the test fails on
  an assertion; no report has been reviewed yet.
- GPU busy: 77% of the run; 52% before the overlap change at 20:38, 84% after. Earlier find stages ran almost without tool time,
  so most idle time there was in failed attempts and hand-offs.
- Waste to fix in the script: the model ran some builds in the background and slept on them (7 min, 5.5 of them in the attempt that
  timed out), and files are cut into 300-line parts with very short tails (2 and 5 lines). Refused `git log` calls are not a fault:
  git is blocked on purpose, so a run cannot read a later fix in history.
- All test patches apply to `359a0dd6`. None of the hunted source files changed since the run's base commits.

### Against earlier findings (by file and claim)

| Report | Earlier | Note |
|---|---|---|
| L4 (`Program.Quality.cs`, marks reach a light with the same file name) | Q-116, marked fixed (`9e7f16ab`) | The run's base has that fix. Either it missed a path or the test is wrong: check first |
| L11 (`MosaicBuilder.cs`, new combined image with the old count map) | Q-111, judged false | Same situation; Q-111 was false because the next run recombines. Weigh L11's test against that |
| The other nine | none found | New |

L8 (`PlaybackCoordinator.cs`, playback uses the shown frame's stretch) has no test: the model ran past its output limit.
