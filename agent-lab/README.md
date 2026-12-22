# agent-lab

Scripts and data for running a local model (Qwen through Ollama) as a bug finder, double checker, test writer and fixer on a
project's code. The folder holds no project code. It is copied as one folder and pointed at a project's repository with
`-RepoRoot`. The notes in `data/` are Starcross's; MarsTown only keeps them here.

## Layout

```text
agent-lab/
  README.md
  .gitignore              large or regenerated run folders and *.db
  scripts/                PowerShell scripts, each with a *.Tests.ps1 (Pester 3)
  data/<project>/         one folder per project, named for the lower-case leaf of its repository folder
    Qwen_Findings_*.md    what qwen-hunt.ps1 reported, one file per day (Q-numbers run through all days)
    Qwen_Triage.md        index of every report with its status (qwen-triage.ps1 adds rows)
    Qwen_Check/           double-check results, Floyd's verdicts, comparisons
    Qwen_Timing.md, Qwen_Notes_*.md, Qwen_Rules.md, Qwen_Check_Report_*.md, Qwen_Experiment_Plan_*.md
    quota.csv, quota.xlsx plan-quota log (log-quota.ps1)
    pipeline-runs/<run>/  report.md and results.jsonl of each qwen-pipeline.ps1 run
```

Only `report.md` and `results.jsonl` of a run are kept in git. Its `work/`, `patches/`, `logs/` and `answers/` folders are
git-ignored (`bva-runs/` the same way), so a copy of the folder stays small.

## Copying it to another machine

Copy the `agent-lab` folder. Each machine also needs Windows PowerShell 5.1, git, the `claude` command (on the PATH or in the
WinGet packages), Ollama with the model already installed (nothing is downloaded: a model that is not installed is refused),
and a clone of the target project. Pester 3 runs the tests:
`powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/<name>.Tests.ps1"`.

## Running the scripts

Every script that starts a local model needs `-Harness claude` (or `gemini`); there is no default. Every script that reads or
changes the project's code needs `-RepoRoot <path to the project's repository>`, with no default. `-DataRoot` names the
project's data folder; it defaults to `agent-lab\data\<leaf name of -RepoRoot, lower case>`. When `-RepoRoot` is a worktree
folder, pass `-DataRoot` too, or the data folder is named after the worktree. Run from the agent-lab folder; the examples use Starcross.

```powershell
$repo = 'C:\GitProjects\Starcross'
# Preflight (no model loaded), then a live round trip (uses the GPU)
powershell -NoProfile -File scripts/local-agent-selftest.ps1 -RepoRoot $repo -Model qwen3.8:27b
# One task in a new worktree outside the repository; commits nothing
powershell -NoProfile -File scripts/local-agent.ps1 -RepoRoot $repo -Harness claude -Model qwen3.8:27b -Task 'Fix X' -Test Starcross.Core.Tests
# Hunt for bugs in the most changed source files; writes <DataRoot>\Qwen_Findings_<date>.md
powershell -NoProfile -File scripts/qwen-hunt.ps1 -RepoRoot $repo -Harness claude -Model qwen3.8:27b -Hours 8 -RulesPath data/starcross/Qwen_Rules.md -ProjectDescription 'an astrophotography stacking program'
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
powershell -NoProfile -File scripts/qwen-priors.ps1 -RepoRoot $repo -From 98 -Out data/starcross/Qwen_Check/priors.md
# Qwen's double check against Floyd's verdicts (files and folders named explicitly)
powershell -NoProfile -File scripts/qwen-compare.ps1 -Qwen data/starcross/Qwen_Check/qwen_2026-12-20.md -FloydFolder data/starcross/Qwen_Check -Out data/starcross/Qwen_Check_Report_2026-12-20.md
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
- `-HidePaths` (default `docs/Qwen_*`, orchestration and notes files): files in the project that hold earlier verdicts. The
  model never sees them.
- Calibration (`scripts/qwen-calibration.json`) names Starcross commits. `qwen-pipeline.ps1 -Calibration` takes another file;
  a missing file skips the calibration phase.
- Optional: `-ChildEnvironment @{ NAME = 'value' }` on `qwen-bva.ps1` for variables the project's tests need (Starcross:
  `STARCROSS_NO_GPU = '1'`, `STARCROSS_TEST_HANG_TIMEOUT = '2m'`).
- Optional: `data/<project>/lab-project.psd1`, a hashtable of parameter name = value. `qwen-bva.ps1` takes from it each
  parameter its caller left out (an argument given always wins) and prints which. Starcross's sets `-ChildEnvironment`,
  `-ExcludeSource`, `-ExcludeTestProject` and `-ProjectDescription`, so a bva run on Starcross keeps the GPU shut even when the
  command line forgets it. Other scripts do not read it yet.

## Rules

The rules the model is given for each Starcross file are `data/starcross/Qwen_Rules.md`; what was learned about prompts,
timing and mistakes is in `data/starcross/Qwen_Notes_*.md` and `Qwen_Timing.md`. They are not repeated here. The experiment plan
for the find-and-test pipeline is `data/starcross/Qwen_Experiment_Plan_Find_And_Test.md`.

## Moved from Starcross

On 2026-12-21 the Qwen Bug Hunt moved here from the Starcross repository: agent-lab is now the only home of its scripts
(`local-agent*.ps1` and `log-quota.ps1` included) and of all its Starcross data: the process documents (`Qwen_Rules.md`,
`Qwen_Timing.md`, `Qwen_Notes_*.md`, `Qwen_Experiment_Plan_Find_And_Test.md`) and the findings, triage and checks
(`Qwen_Findings_*.md`, `Qwen_Triage.md`, `Qwen_Check_Report_*.md`, `Qwen_Check/`). Starcross keeps none of them. Picard keeps
`Qwen_Timing.md`, the daily `Qwen_Notes_<date>.md` and `Qwen_Triage.md` in `data/starcross/`. In the documents written before
the move, `src/`, `tests/` and `dev_tools/` paths are in the Starcross repository; `tools/qwen-*.ps1` and
`tools/qwen-calibration.json` are now `scripts/` here, and `docs/Qwen_*` files are in `data/starcross/`. Starcross's quota log
stays its own: Picard writes it with `.marstown/tools/log-quota.ps1` to Starcross's `dev_tools/quota.csv`.

The `-HidePaths` defaults still name `docs/Qwen_*` and `tools/qwen-calibration.json`: the calibration runs on old Starcross
commits, which hold those files.
