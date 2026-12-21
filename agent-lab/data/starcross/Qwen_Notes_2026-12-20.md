# Qwen notes, 2026-12-20 (Picard)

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
