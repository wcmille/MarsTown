# Qwen notes, 2026-12-19 (Picard)

Part of the Qwen Bug Hunt; moved here from Starcross `docs/` on 2026-12-21 (see `../../README.md`, Moved from Starcross).

What works and what does not with local models run by `tools/local-agent.ps1`, one section for each model.

## qwen3-coder:30b

### Setup

Ollama 0.40.24 on the developer's RTX 5090, a 65536-token context, about 25 GB of video memory, wholly on the GPU.
Claude Code 2.1.351 drives it, with the tools Read, Edit, Write, Glob, Grep and Bash. Bash is allowed to run
`tools/check.ps1 -Only <test project>` and what Claude Code permits without asking; there is no web access and no MCP server.

### Runs

| Task | Time | Refused calls | Outcome |
|---|---|---|---|
| Fix an even-length median bug (toy repository) | 1.5 min, 80 s of it loading | not counted | Correct |
| Find an untested case in Normalize and add a test (minimal mode, 3 tools) | 2.1 min | many | No change; described a gap without reading the code |
| The same, with all six tools | 1.3 min | 8 | A test for clamping already tested, in a doubled folder, failing the format check; reported success |
| Add two named `InlineData` cases (worktree inside the repository) | 0.4 min | 5 | No change; reached for files outside its worktree |
| The same, worktree outside the repository | 0.7 min | 0 | Correct, checks passed (`0f2c7ae9`) |

The script changed between runs, so the first four show its faults as well as the model's.

### Works

- A small change where the task names the file and the exact cases.
- Using the file and search tools, and running the check command.

### Does not work

- Judging what is worth doing. Asked for an untested case, it did not find that the case was covered.
- Its report. It claimed passing checks for a file it had not checked, and a gap that did not exist.
- Commands outside what it is allowed: it tries PowerShell, `dotnet` and `cd` and carries on around the refusal.

### Lessons

- Go by the diff and the script's `Check`, never by what Qwen says.
- Name the files, the exact cases and what done looks like.
- Keep its worktree outside the repository, or it loads the `CLAUDE.md` above and reads paths it may not.
- Do not use Claude Code's `--bare` mode: it removes Write, Glob, Grep and `CLAUDE.md`.

### Trial: find, test and fix known bugs

Each case is the commit before one of Floyd's fixes, so the right answer is known. git was denied.

### Find (10 files, a general checklist): 0 of 10

12 to 30 s a file, 0 or 1 refused calls, no file changed. In one file it looked at the faulty line and explained it wrongly;
in the others it answered `NO BUG` or made a claim that was not the bug.

### Write a failing test (told the bug): 2 of 5 good, 1 partly

A good test fails before Floyd's fix and passes after it.

| Bug (fix commit) | Time | Refused | Outcome |
|---|---|---|---|
| Stack method in capitals (`96ae75be`) | 2.3 min | 4 | Partly: one test good, a second fails even with the fix. Wrote a stray `MEMORY.md` |
| Coverage lost on fallback (`52f44582`) | 1.4 min | 6 | Did not build. Changed the source though told not to |
| Fingerprint ignores mark order (`88bebf8b`) | 4.7 min | 2 | Good |
| Relative export folder (`687303c5`) | 2.6 min | 2 | Good |
| Time rounding in the report (`6ee3673b`) | 15.8 min | 0 | Did not build. Changed the source, then looped on `echo SUCCESS` until stopped |

### Fix (given Floyd's failing test): 1 of 4 good

| Bug | Time | Refused | Outcome |
|---|---|---|---|
| `96ae75be` | 7.1 min | 5 | Passes, but lists three spellings of each word, so `Winsorized-sigma` is still refused |
| `52f44582` | 5.9 min | 8 | Failed. No change of behavior; six stray Markdown files |
| `88bebf8b` | 7.8 min | 10 | No change |
| `687303c5` | 3.8 min | 5 | Good, the same behavior as Floyd's fix. Left a stray `debug_test.cs` |
| `6ee3673b` | | | Not finished: the developer stopped the trial |

### Not run

A second find trial, which has it trace each method with awkward inputs, one kind of bug a run, on the buggy and the fixed
files (80 runs). The developer paused it before it began.

### Memory and context

With one 65536-token context the card held about 25 GB for the model; the context alone was 6 GB. Over the find runs the
largest request used 43886 tokens and none was cut short. The looped run filled the context, and Ollama then cut it
(`truncated = 1` in `%LOCALAPPDATA%\Ollama\server.log`).

### Lessons

- It does not find bugs from a general checklist.
- It can write a test or a small fix when the bug is described and the code is simple. Check each: run the test before and
  after, and try inputs the test does not use.
- A passing test does not make a fix right.
- It does not keep to "do not change src", and it writes files nobody asked for. Read the whole list of changed files.
- It can loop without end. `local-agent.ps1` now stops a run after 15 minutes.

## qwen3.8:27b

### Setup

Same machine and script, a 131072-token context, wholly on the GPU: about 15 GB for the model and 8.5 GB for the context,
29.6 GB of the card in use. A 15-minute limit a run. A first try at 65536 tokens failed on the first case: the request
outgrew the context, Ollama cut the task off the front and every retry got `500 no user query found in messages`.

### Find (the same checklist): 5 of 7

The first seven of the ten files. The developer ended the trial there, so cases 8 to 10 and the test and fix runs were
not run. The fast tests shared the GPU during part of the run.

| Bug (fix commit) | Time | Refused | Known bug | Other reports |
|---|---|---|---|---|
| No-data pixels averaged into the sky (`923561a9`) | 7.5 min | 1 | No answer: passed the 128000 output token limit | |
| 60 seconds and day 32 in the report (`6ee3673b`) | 7.2 min | 1 | Found in RA and Dec, not the date | 1, real |
| Decimal point under a German-style setting (`58f862d8`) | 7.8 min | 0 | Missed | 3, all false |
| Stack method in capitals (`96ae75be`) | 3.8 min | 0 | Found | 1, true then (fixed later, `aa2e31c2`) |
| Coverage lost on fallback (`52f44582`) | 8.4 min | 1 | Found | 1, real |
| Fingerprint ignores mark order (`88bebf8b`) | 4.7 min | 6 | Found | |
| Purge follows junctions (`3246cfa7`) | 3.7 min | 0 | Found | 2, real (one narrower than claimed) |

No file was changed. The reports name the line, a concrete input and what goes wrong.

Of the eight other reports, five were real and three false (case 3's). Floyd reproduced the four that were still
unchecked with failing tests and fixed them (`a9a6d32a`, `f728ef98`, `2b603640`, `d1b7f9f3`), about 41,000 tokens a
bug. One named the wrong exception (`IOException` was thrown, not `UnauthorizedAccessException`).

### Lessons

- It is worth using to find bugs in one named file.
- A report reads as certain whether it is true or not. Reproduce each one before acting on it.
- Its claims about the platform can be wrong (it said `DirectoryNotFoundException` is not an `IOException`).
- Give it 131072 tokens (`-Context 131072`).
- Its skill at writing tests and fixes is not measured yet.

## Any local model

- Check a report against the code the model was given, not only today's code: a later commit may have fixed it.

## Old against new hunt wording (six parts, one run each, scored by Picard)

The new wording asked for a caller, skipped far-fetched cases and gave the file's intended behavior.

| | Old | New |
|---|---|---|
| Known real bugs found again | 4 of 7 (Q-13, 14, 44, 49) | 2 of 7 (Q-13, 39) |
| Known false reports repeated | 1 (Q-66) | 2 (Q-38, 66) |
| Parts finished | 6 of 6 | 5 of 6 (one passed the 128,000 output token limit) |
| Reports | 14 | 8 |

- The new wording did not meet the agreed bar (about as many real, at most half as many false), so the old wording is back. `-RulesPath` still works when named; no rules are used by default. `SUMMARY` and `CALLER` lines stay.
- One run each, so chance matters: the old wording itself found only 4 of the 7 a second time. A single pass misses a large share of what the model can find.
- Judge far-fetched reports in the double-check stage, not in the find stage.

## Four-stage experiment

`tools/qwen-pipeline.ps1` finds, double-checks, writes a failing test and fixes, with the script deciding whether a test or fix is good. It calibrates on 16 judged reports and 5 fixed bugs first. Output: `dev_tools/qwen-pipeline/<date-time>/report.md`.

### Results (run-1, stopped after 4.2 of 8 hours)

| Phase | Stage time | Result |
|---|---|---|
| Calibration | 64 min | Double check agreed on 6 of 8 real and 6 of 8 false; 5 of 5 tests and fixes passed the script |
| Live: find | 102 min | 17 parts: 6 reported, 10 no bug, 1 hit the output limit |
| Live: double check | 16 min | 7 reports: 4 called real, 3 rejected (none of the 3 was checked further) |
| Live: test and fix | 69 min | 4 tests and 3 fixes passed the script; 1 test attempt timed out |

Sonnet's review of the four live bugs and the trial's:

| Bug | Real | Qwen's test | Qwen's fix | Commit |
|---|---|---|---|---|
| L2 missing files cannot be located from the run warning | yes | kept | kept | 4283b7fd |
| L5 Stop keeps indexing | **no** | read source text, invented an enum value | changed nothing | rejected |
| L6 stopped batched run loses lines | yes | kept | dropped earlier details on a failed stage; corrected | 8cdac13e |
| L7 catalog import never places asteroids | yes | kept | none (not tried) | 8662c7f9 |
| Trial: `--from stack` refused | yes | kept | one line kept; the rest was leftover debugging code | 71d30099 |

- The double check's REAL was right 3 times in 4 on live reports. Too few to give a rate.
- **"Verified" can be fooled.** L5 passed the script with a test that parses source text and a fix that changes nothing. A test that reads source files should be refused.
- Claims about .NET or WinUI behavior went unchecked (Q-81, Q-90, L5). The double check should be told to check them.
- Calibration against the known answers is in the report; Q-44 and Q-77 may be errors in our answers, not Qwen's.
- UI code (`Starcross.App`) was the weak area: the one timeout and the one false bug.
- Open limit from L7: a manifest that already holds the false reason is retried on the next catalog import, but the stage's `CanSolveNow` still does not treat it as solvable.
- Claude cost: the review used about 160k subagent tokens; the weekly figure stayed at 86%.

## Boundary value analysis, batch 1 (`qwen-bva.ps1`, harness `claude`)

- Seed: the edge-margin test of `StarDetectorTests`. 14.1 min, 41 tool calls, 17 files read, about 71k output tokens (207k characters of thinking). No test file was written.
- It ended `context-full`: the last request that succeeded was 100k of 131k (the next, about 119k with the reasoning kept, is not recorded), then Ollama's "no user query found in messages" error.
- Likely cause (inferred from the log): long reasoning stays in the context, and the prompt asks for the boundaries of every input of a large piece of code.
- Lesson to try: ask for one input area of the seed's code, a cap on rows, few files, and the file written early.
- Same seed with the narrow prompt: 7.9 min, 19 tool calls, 5 files, peak 70k, about 51k output tokens. It wrote 3 rows (margin distance 7, 8, 9), each with a source; all passed, so the file was dropped.

## One-hour run, seeds 2 to 18

- 17 seeds in about an hour, about 3.5 min each. 12 ran their rows (about 70 rows), 1 row failed and the second run rejected it. No bug, no fix.
- 5 seeds gave nothing: S4 did not build twice; S12 named no source for its rows; S5, S7 and S15 were refused by the script's GPU check.
- The GPU check matches the letters "gpu" anywhere, so S5 (a stand-in surface), S7 (`GpuException`) and S15 (a spec path in a comment) look like false refusals; their rows never ran.
- First builds failed on 5 of 17 (S2, S3, S4, S6, S8); the retry saved 4. Errors seen: missing names (CS0103), type mistakes, a repeated local name (CS0136).
