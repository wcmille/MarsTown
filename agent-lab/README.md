# agent-lab

Scripts for running a local model (Qwen through Ollama) as a bug finder, double checker, test writer and fixer on a
project's code. The folder holds no project code and no project's results. It is copied as one folder and pointed at a
project's repository with `-RepoRoot`. Each project keeps its own results, in its own repository: `docs/agent-lab/`.

## Layout

```text
agent-lab/
  README.md
  .gitignore              keeps results out of this folder
  scripts/                PowerShell scripts, each with a *.Tests.ps1 (Pester 3)

<project>/docs/agent-lab/ the data folder, in the main checkout of the project the scripts ran on
    Qwen_Findings_*.md    what qwen-hunt.ps1 reported, one file per day (Q-numbers run through all days)
    Qwen_Triage.md        index of every report with its status (qwen-triage.ps1 adds rows)
    Qwen_Check/           double-check results, Floyd's verdicts, comparisons
    Qwen_Timing.md, Qwen_Notes_*.md, Qwen_Rules.md, Qwen_Check_Report_*.md, Qwen_Experiment_Plan_*.md
    quota.csv, quota.xlsx plan-quota log (log-quota.ps1)
    pipeline-runs/<run>/  report.md and results.jsonl of each qwen-pipeline.ps1 run
```

The project decides what it commits. A run's `work/`, `patches/`, `logs/` and `answers/` folders are large or regenerated
(`bva-runs/` the same way): the project ignores them with a `.gitignore` in `docs/agent-lab/` (Starcross's is the example).

## Copying it to another machine

Copy the `agent-lab` folder. Each machine also needs Windows PowerShell 5.1, git, the `claude` command (on the PATH or in the
WinGet packages), Ollama with the model already installed (nothing is downloaded: a model that is not installed is refused),
and a clone of the target project. Pester 3 runs the tests:
`powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/<name>.Tests.ps1"`.

## Running the scripts

Every script that starts a local model needs `-Harness claude` (or `gemini`); there is no default. Every script that reads or
changes the project's code needs `-RepoRoot <path to the project's repository>`, with no default. `-DataRoot` names the
project's data folder; it defaults to `docs\agent-lab` in the main checkout of `-RepoRoot`, so a run on a worktree keeps its
results when the worktree is removed. Run from the agent-lab folder; the examples use Starcross.

```powershell
$repo = 'C:\GitProjects\Starcross'
# Preflight (no model loaded), then a live round trip (uses the GPU)
powershell -NoProfile -File scripts/local-agent-selftest.ps1 -RepoRoot $repo -Model qwen3.8:27b
# One task in a new worktree outside the repository; commits nothing
powershell -NoProfile -File scripts/local-agent.ps1 -RepoRoot $repo -Harness claude -Model qwen3.8:27b -Task 'Fix X' -Test Starcross.Core.Tests
# Hunt for bugs in the most changed source files; writes <DataRoot>\Qwen_Findings_<date>.md
powershell -NoProfile -File scripts/qwen-hunt.ps1 -RepoRoot $repo -Harness claude -Model qwen3.8:27b -Hours 8 -RulesPath $repo\docs\agent-lab\Qwen_Rules.md -ProjectDescription 'an astrophotography stacking program'
# Add new reports to <DataRoot>\Qwen_Triage.md (edit Status by hand afterwards)
powershell -NoProfile -File scripts/qwen-triage.ps1 -RepoRoot $repo -Priority2Pattern '/Catalog/|^src/Starcross\.App\.Core/Projects/' -Priority3Pattern '^src/Starcross\.App(\.Core)?/'
# Qwen double-checks the newest findings file; resumes where it stopped
powershell -NoProfile -File scripts/qwen-check.ps1 -RepoRoot $repo -Harness claude
# Find, double check, write a failing test, fix; every stage a fresh run; resumes with the same -Out
powershell -NoProfile -File scripts/qwen-pipeline.ps1 -RepoRoot $repo -Harness claude -TestProjectMap @{ '^Starcross\.App' = 'Starcross.App.Core.Tests' } -DefaultTestProject Starcross.Core.Tests
# Find and a failing test only (no calibration, double check or fix); files are repository-relative and run in the order given; one test retry, none after a passing test
powershell -NoProfile -File scripts/qwen-pipeline.ps1 -Harness claude -RepoRoot $repo -FindAndTest -Hours 8 -Files src/Starcross.Cli/Program.Stack.cs,src/Starcross.Cli/Program.Gradient.cs
# (report.md of that run: tests ready for review, reports without a verified test, a loop table; results.jsonl records carry end, check_start and gpu_wait_minutes for joining a GPU sample file)
# There the check of a finished test runs in the background while the next model run goes on (one model run and one check at a time; qwen-pipeline-check.ps1 runs it).
# A test is recorded when its check ends (check_end, overlapped_minutes); the stop file lets a running check finish, and after Ctrl+C that test is made again on resume.
# Boundary value tests from existing fast tests; -SelectOnly picks seeds without a model
powershell -NoProfile -File scripts/qwen-bva.ps1 -RepoRoot $repo -Harness claude -SelectOnly -ExcludeSource 'src/Starcross.App/*','src/Starcross.Compute.Gpu/*' -ExcludeTestProject Starcross.App.Tests -ChildEnvironment @{ STARCROSS_NO_GPU = '1'; STARCROSS_TEST_HANG_TIMEOUT = '2m' }
# Real-versus-not-real rates by area and priority from the triage file (no repository needed with -Triage)
powershell -NoProfile -File scripts/qwen-priors.ps1 -RepoRoot $repo -From 98 -Out $repo\docs\agent-lab\Qwen_Check\priors.md
# Qwen's double check against Floyd's verdicts (files and folders named explicitly)
powershell -NoProfile -File scripts/qwen-compare.ps1 -Qwen $repo\docs\agent-lab\Qwen_Check\qwen_2026-12-20.md -FloydFolder $repo\docs\agent-lab\Qwen_Check -Out $repo\docs\agent-lab\Qwen_Check_Report_2026-12-20.md
# One quota row (appends to <DataRoot>\quota.csv)
powershell -NoProfile -File scripts/log-quota.ps1 -RepoRoot $repo -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 151177
```

Stopping: `qwen-hunt.ps1` stops when `<DataRoot>\qwen-hunt.stop` exists, `qwen-pipeline.ps1` and `qwen-bva.ps1` when
`<Out>\stop` exists, `qwen-check.ps1` when a file `stop` exists next to its `-Out`; each finishes its current stage first.
All of them wait while a GPU lock file (`-GpuLock`, default `dev_tools\.gpu.lock`, relative to each worktree) exists.

## What a new project needs

- A git repository the scripts can add worktrees to, with `CLAUDE.md` (or `GEMINI.md` for `-Harness gemini`).
- For the hunt, pipeline and bva scripts: C# sources under `src/`, tests under `tests/<Project>/<Project>.csproj`, xUnit tests.
- A check script, `tools/check.ps1` by default (`-CheckScript`), taking `-Only <test project>` and printing
  `FAILING <test>: <message>` and `build|restore|format: exit N` lines. `qwen-pipeline.ps1 -CheckCommand` names a script
  taking `-Worktree` and `-Project` instead. The check must leave GPU tests out.
- `-ProjectDescription` (for example `'a tiny compiler'`), which the prompts use; the default is `a software program`.
- `-HidePaths` (default `docs/agent-lab/*`, `docs/Qwen_*`, orchestration and notes files): files in the project that hold
  earlier verdicts. The model never sees them.
- Calibration (`scripts/qwen-calibration.json`) names Starcross commits. `qwen-pipeline.ps1 -Calibration` takes another file;
  a missing file skips the calibration phase.
- Optional: `-ChildEnvironment @{ NAME = 'value' }` on `qwen-bva.ps1` for variables the project's tests need (Starcross:
  `STARCROSS_NO_GPU = '1'`, `STARCROSS_TEST_HANG_TIMEOUT = '2m'`).
- Optional: `docs/agent-lab/lab-project.psd1` in the project, a hashtable of parameter name = value. `qwen-bva.ps1` takes from it each
  parameter its caller left out (an argument given always wins) and prints which. Starcross's sets `-ChildEnvironment`,
  `-ExcludeSource`, `-ExcludeTestProject` and `-ProjectDescription`, so a bva run on Starcross keeps the GPU shut even when the
  command line forgets it. Other scripts do not read it yet.

## Rules

The rules the model is given for each Starcross file are `Qwen_Rules.md` in Starcross's `docs/agent-lab/`; what was learned
about prompts, timing and mistakes is in `Qwen_Notes_*.md` and `Qwen_Timing.md` there, with the experiment plan for the
find-and-test pipeline (`Qwen_Experiment_Plan_Find_And_Test.md`). They are not repeated here.

## Moved from Starcross

On 2026-12-21 the scripts of the Qwen Bug Hunt moved here from the Starcross repository (`local-agent*.ps1` and
`log-quota.ps1` included): agent-lab is their only home. The Starcross data came with them and was kept in `data/starcross/`
here for a day. On 2026-12-22 the developer ruled that a project using this code base does not store its results in this
repository, and the data went back to Starcross, to `docs/agent-lab/` (process documents, findings, triage, checks, run
reports and its lab quota log). Picard keeps `Qwen_Timing.md`, the daily `Qwen_Notes_<date>.md` and `Qwen_Triage.md` there.
In the documents written before the first move, `src/`, `tests/` and `dev_tools/` paths are in the Starcross repository;
`tools/qwen-*.ps1` and `tools/qwen-calibration.json` are now `scripts/` here, and `docs/Qwen_*` and `data/starcross/` files
are in Starcross's `docs/agent-lab/`. Starcross's plan quota log stays its own: Picard writes it with
`.marstown/tools/log-quota.ps1` to Starcross's `dev_tools/quota.csv`.

The `-HidePaths` defaults still name `docs/Qwen_*` and `tools/qwen-calibration.json`: the calibration runs on old Starcross
commits, which hold those files.
