<#
.SYNOPSIS
  Measure how well a local model finds a bug, double-checks it, writes a failing test and fixes it.
.DESCRIPTION
  qwen-pipeline.ps1 -RepoRoot <project repository> -Harness <claude|gemini> [-DataRoot <folder>] [-Out <folder>] [-Hours 8] [-CalibrationHours 2]
  Every stage is a fresh local-agent.ps1 run. The calibration phase (qwen-calibration.json next to this script, whose commits are Starcross's; -Calibration names another) comes first, with
  answers already known and never shown to the model. The live phase then takes one part of a source file at a time
  (qwen-hunt.ps1) and carries each report through: double check, failing test (only if REAL, and for every 4th
  NOT REAL), fix. The script, not the model, decides whether a test or a fix is good.
  In -Out: results.jsonl (one record per stage attempt), report.md (rewritten after every stage), patches, answers
  and logs. Nothing is committed to any branch.
  To stop: make the file <Out>\stop (the current stage is finished first), or press Ctrl+C (the current stage is
  lost). To resume: the same command with the same -Out; finished stages are not run again, and -Hours counts the
  stage time already recorded there.
  No stage starts while GPU tests hold the lock file -GpuLock (default dev_tools/.gpu.lock) in any worktree; that waiting is not in the stage times.
  -Out defaults to <DataRoot>\pipeline-runs\<time>; -DataRoot defaults to <agent-lab>\data\<leaf name of -RepoRoot, lower case>,
  and also holds Qwen_Findings*.md (parts already checked) and Qwen_Rules.md (what each file is meant to do).
  Expects of the project (a C# and xUnit layout): a git repository with sources in src/ and tests in tests/<Project>/<Project>.csproj,
  and a check script (-CheckScript, default tools/check.ps1, relative to the repository) that takes -Only <test project> and prints
  "FAILING <test>: <message>" lines and "build:/restore:/format: exit N" lines like the Starcross one. -CheckCommand names a script
  taking -Worktree and -Project in its place. -CheckScriptSource is the current copy of the check script put into every old base
  (default <RepoRoot>\<CheckScript>). -TestProjectMap (regex on the project folder under src => test project) and
  -DefaultTestProject choose the test project when src/<Name> has no tests/<Name>.Tests. -HidePaths are files of the project that
  hold earlier verdicts, left out of what the model sees.
  -FindAndTest -Files <repository-relative files, in order> runs a shorter loop with no calibration: for each part of those files,
  find, then one failing test for every report (one retry, none after a test that passes), and nothing else - no double check
  and no fix. report.md then lists the verified tests for review, the reports without one, and a loop table. Records also
  carry end, check_start and gpu_wait_minutes, so that a GPU utilization sample file can be joined to the stages.
  In that mode the check of a finished test runs in the background (on the CPU) while the next model run goes on: still
  one model run at a time, and at most one such check. A test's record is written when its check has ended, so
  results.jsonl is not in stage order; a retry it earns is the next model run. The stop file and -Hours start no new
  model run, and a running check is finished and recorded. Ctrl+C stops the check too; its test is made again on resume.
  Times in a record: start to end is the model run (minutes, its length); check_start to check_end is its check
  (verify_minutes, its length, plus the baseline check if one was needed); overlapped_minutes is the part of the check
  that ran beside a model run, so a record cost minutes + verify_minutes - overlapped_minutes of the run's time.
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('claude', 'gemini')][string]$Harness,
    [string]$Model = 'qwen3.8:27b',
    [string]$Out,
    [double]$Hours = 8,
    [double]$CalibrationHours = 2,
    [switch]$FindAndTest,
    [string[]]$Files,
    [string]$Calibration,
    [int]$Context = 131072,
    [double]$TimeLimitMinutes = 15,
    [string]$Since = '2 weeks ago',
    [int]$PartLines = 300,
    [int]$TailLines = 50,
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string]$DataRoot,
    [string]$Runner,
    [string]$CheckCommand,
    [string]$CheckScript = 'tools/check.ps1',
    [string]$CheckScriptSource,
    [string]$GpuLock = 'dev_tools\.gpu.lock',
    [string]$ProjectDescription = 'a software program',
    [System.Collections.IDictionary]$TestProjectMap = @{},
    [string]$DefaultTestProject,
    [string[]]$HidePaths = @('docs/Qwen_*', 'docs/Orchestration_*', 'docs/*_Notes_*', 'tools/qwen-calibration.json'),
    [string]$ClaudePath = '',
    [int]$WaitSeconds = 60
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'lab-paths.ps1')
. (Join-Path $PSScriptRoot 'qwen-parts.ps1')
$DataRoot = Resolve-DataRoot -RepoRoot $RepoRoot -DataRoot $DataRoot -LabRoot (Split-Path -Parent $PSScriptRoot)
if (-not $CheckScriptSource) { $CheckScriptSource = Join-Path $RepoRoot ($CheckScript -replace '/', '\') }
if (-not $Runner) { $Runner = Join-Path $PSScriptRoot 'local-agent.ps1' }
if (-not $Calibration) { $Calibration = Join-Path $PSScriptRoot 'qwen-calibration.json' }
if (-not $Out) { $Out = Join-Path $DataRoot "pipeline-runs\$(Get-Date -Format 'yyyyMMdd-HHmmss')" }
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
$hunt = Join-Path $PSScriptRoot 'qwen-hunt.ps1'
$checkRun = Join-Path $PSScriptRoot 'qwen-pipeline-check.ps1'
$utf8 = New-Object Text.UTF8Encoding $false
$clock = [Diagnostics.Stopwatch]::StartNew()

# The desktop app's install does not put claude on the PATH.
if (-not $ClaudePath) {
    $ClaudePath = 'claude'
    if (-not (Get-Command claude -ErrorAction SilentlyContinue)) {
        $found = Get-Item (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages\Anthropic.ClaudeCode_*\claude.exe') -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($found) { $ClaudePath = $found.FullName }
    }
}

foreach ($folder in '', 'patches', 'answers', 'logs', 'work') {
    New-Item -ItemType Directory -Path (Join-Path $Out $folder) -Force | Out-Null
}
$results = Join-Path $Out 'results.jsonl'
$stopFile = Join-Path $Out 'stop'
Remove-Item $stopFile -ErrorAction SilentlyContinue

# The latest record of each stage attempt, in the order first made.
$records = [ordered]@{}
if (Test-Path $results) {
    foreach ($line in Get-Content $results -Encoding UTF8) {
        # A line cut short by a killed run is that stage not done.
        try { $r = $line | ConvertFrom-Json } catch { continue }
        $records["$($r.phase)|$($r.candidate)|$($r.stage)|$($r.attempt)"] = $r
    }
}
function Get-SpentMinutes([string]$Phase) {
    $sum = 0.0
    foreach ($r in $records.Values) { if (-not $Phase -or $r.phase -eq $Phase) { $sum += $r.minutes + $r.verify_minutes - $r.overlapped_minutes } }
    $sum
}
$earlier = Get-SpentMinutes
$practiceItems = 0
$practiceReports = @{}
if (Test-Path $Calibration) {
    foreach ($entry in @(Get-Content $Calibration -Raw -Encoding UTF8 | ConvertFrom-Json | ForEach-Object { $_ })) { $practiceReports[$entry.id] = "$($entry.report)" }
}
$tempCommits = @{}
$errorsInARow = 0
# -FindAndTest: the one check running in the background, the retries its results earned, and when models ran.
$pending = $null
$retries = New-Object Collections.Generic.Queue[object]
$modelRuns = New-Object Collections.Generic.List[object]

# Quiet git: its warnings on stderr would otherwise end the script.
function Invoke-Git { $ErrorActionPreference = 'Continue'; & git @args 2>$null }

function Test-Continue([string]$Phase) {
    if ((Test-Path $stopFile) -or $script:errorsInARow -ge 3) { return $false }
    if ($earlier + $clock.Elapsed.TotalMinutes -ge $Hours * 60) { return $false }
    if ($Phase -eq 'calibration' -and (Get-SpentMinutes 'calibration') -ge $CalibrationHours * 60) { return $false }
    $true
}

# A test run in any worktree takes the card.
function Test-GpuBusy {
    $trees = @(Invoke-Git -C $RepoRoot worktree list --porcelain | Where-Object { $_ -like 'worktree *' } | ForEach-Object { $_.Substring(9) })
    @($trees | Where-Object { $GpuLock -and (Test-Path (Join-Path $_ $GpuLock)) }).Count -gt 0
}

# Returns the minutes spent waiting.
function Wait-Gpu([string]$Phase) {
    $waited = [Diagnostics.Stopwatch]::StartNew()
    while ((Test-Continue $Phase) -and (Test-GpuBusy)) {
        Write-Host 'qwen-pipeline: waiting, GPU tests are running'
        Start-Sleep -Seconds $WaitSeconds
    }
    [Math]::Round($waited.Elapsed.TotalMinutes, 2)
}

# A commit on no branch: -Parent with -Patch applied, or without the files that hold earlier verdicts.
function New-TempCommit([string]$Parent, [string]$Patch, [string]$Note) {
    $index = Join-Path $Out 'work\index'
    Remove-Item $index -ErrorAction SilentlyContinue
    $env:GIT_INDEX_FILE = $index
    try {
        Invoke-Git -C $RepoRoot read-tree $Parent
        if ($Patch) {
            Invoke-Git -C $RepoRoot apply --cached --whitespace=nowarn $Patch
            if ($LASTEXITCODE -ne 0) { throw "qwen-pipeline: $Patch does not apply to $Parent." }
        } else {
            $hidden = @(Invoke-Git -C $RepoRoot ls-files @HidePaths)
            if ($hidden) { Invoke-Git -C $RepoRoot update-index --force-remove @hidden }
            # An old commit has an old check script; the model and the verdict both use today's.
            if ((Invoke-Git -C $RepoRoot ls-files $CheckScript) -and (Test-Path $CheckScriptSource)) {
                $blob = Invoke-Git -C $RepoRoot hash-object -w --path=$CheckScript $CheckScriptSource
                Invoke-Git -C $RepoRoot update-index --cacheinfo "100644,$blob,$CheckScript"
            }
        }
        $tree = Invoke-Git -C $RepoRoot write-tree
        $commit = Invoke-Git -C $RepoRoot -c user.name=qwen-pipeline -c user.email=qwen@localhost commit-tree $tree -p $Parent -m "qwen-pipeline temporary: $Note ($Out)"
    } finally {
        Remove-Item env:GIT_INDEX_FILE
    }
    if (-not $commit) { throw "qwen-pipeline: could not make a commit on $Parent." }
    $tempCommits["$commit"] = $true
    "$commit"
}

# The runs of this script are the local-agent worktrees that sit on one of its temporary commits.
function Remove-Runs {
    $path = $null; $head = $null
    foreach ($line in @(Invoke-Git -C $RepoRoot worktree list --porcelain)) {
        if ($line -like 'worktree *') { $path = $line.Substring(9) }
        elseif ($line -like 'HEAD *') { $head = $line.Substring(5) }
        elseif ($line -like 'branch refs/heads/local-agent/*' -and $tempCommits.ContainsKey($head) -and
            -not ($script:pending -and $line.Substring(18) -eq $script:pending.branch)) {
            Invoke-Git -C $RepoRoot worktree remove --force $path
            Invoke-Git -C $RepoRoot branch -q -D $line.Substring(18)
        }
    }
}

# Measurements from the run's stream-json log.
function Measure-Log([string]$Path) {
    $m = @{ input_tokens = 0; output_tokens = 0; cache_read_tokens = 0; peak_context = 0; tool_calls = 0; tools = @{}; repeated_calls = 0
        tool_errors = 0; files_read = 0; check_runs = 0; thinking_chars = 0; turns = 0; model_minutes = 0; tokens_partial = $true }
    if (-not $Path -or -not (Test-Path $Path)) { return $m }
    $calls = @{}; $inputs = @{}; $reads = @{}; $messages = @{}; $result = $null
    foreach ($line in [IO.File]::ReadLines($Path)) {
        if ($line -notmatch '"type":"(assistant|user|result)"') { continue }
        try { $event = $line.TrimStart([char]0xFEFF) | ConvertFrom-Json } catch { continue }
        if ($event.type -eq 'result') { $result = $event; continue }
        if ($event.type -eq 'user') {
            $m.tool_errors += @($event.message.content | Where-Object { $_.type -eq 'tool_result' -and $_.is_error }).Count
            continue
        }
        if ($event.type -ne 'assistant') { continue }
        $u = $event.message.usage
        $in = [long]$u.input_tokens + [long]$u.cache_read_input_tokens + [long]$u.cache_creation_input_tokens
        $m.peak_context = [Math]::Max($m.peak_context, $in + [long]$u.output_tokens)
        $messages["$($event.message.id)"] = $in
        foreach ($block in $event.message.content) {
            if ($block.type -eq 'thinking') { $m.thinking_chars += "$($block.thinking)".Length }
            if ($block.type -ne 'tool_use' -or $calls.ContainsKey("$($block.id)")) { continue }
            $calls["$($block.id)"] = $true
            $m.tools["$($block.name)"] = 1 + $m.tools["$($block.name)"]
            $key = "$($block.name) $($block.input | ConvertTo-Json -Compress -Depth 5)"
            if ($inputs.ContainsKey($key)) { $m.repeated_calls++ }
            $inputs[$key] = $true
            if ($block.name -eq 'Read') { $reads["$($block.input.file_path)"] = $true }
            if ($block.name -eq 'Bash' -and "$($block.input.command)" -like "*$(Split-Path -Leaf $CheckScript)*") { $m.check_runs++ }
        }
    }
    $m.tool_calls = $calls.Count
    $m.files_read = $reads.Count
    if ($result) {
        $u = $result.usage
        $m.input_tokens = [long]$u.input_tokens + [long]$u.cache_read_input_tokens + [long]$u.cache_creation_input_tokens
        $m.cache_read_tokens = [long]$u.cache_read_input_tokens
        $m.output_tokens = [long]$u.output_tokens
        $m.turns = [int]$result.num_turns
        $m.model_minutes = [Math]::Round($result.duration_api_ms / 60000, 2)
        $m.tokens_partial = $false
    } else {
        foreach ($value in $messages.Values) { $m.input_tokens += $value }
    }
    $m
}

function ConvertTo-Check($Lines, [int]$Exit) {
    $lines = @($Lines)
    $failures = @(foreach ($line in $lines) {
            if ("$line" -match '^\s*FAILING (?<name>[\w.+`]+)(?<args>\(.*?\))?: (?<message>.*)$') {
                [pscustomobject]@{ Name = $Matches['name']; Method = ($Matches['name'] -split '\.')[-1]; Message = $Matches['message'] }
            }
        })
    [pscustomobject]@{ Exit = $Exit; Lines = $lines; Failures = $failures
        BuildFailed = [bool]($lines -match '^(build|restore)[^:]*: exit [1-9]')
        FormatFailed = [bool]($lines -match '^format[^:]*: exit [1-9]') }
}

function Invoke-Check([string]$Worktree, [string]$Project) {
    $run = & $checkRun -Worktree $Worktree -Project $Project -CheckScript $CheckScript -CheckCommand $CheckCommand
    ConvertTo-Check $run.lines $run.exit
}

# What already fails at the base, so that it is not held against the model.
$baselines = @{}
function Get-Baseline([string]$Commit, [string]$Project) {
    $key = "$Commit $Project"
    if (-not $baselines.ContainsKey($key)) {
        $tree = Join-Path ([IO.Path]::GetTempPath()) "qwen-baseline-$([guid]::NewGuid().ToString('N'))"
        Invoke-Git -C $RepoRoot worktree add -q --detach $tree $Commit
        try { $baselines[$key] = @((Invoke-Check $tree $Project).Failures | ForEach-Object { $_.Name }) }
        finally { Invoke-Git -C $RepoRoot worktree remove --force $tree }
    }
    $baselines[$key]
}

# Stage 3: only tests/ changed, it builds and formats, and the new test fails on an assertion.
# What needs no check: returns a verdict, or the new test methods to check.
function Get-TestScreen([string[]]$Changed, [string]$Patch) {
    if (-not $Changed) { return @{ outcome = 'no-change'; detail = 'no file was changed' } }
    $outside = @($Changed | Where-Object { $_ -notlike 'tests/*' })
    if ($outside) { return @{ outcome = 'src-changed'; detail = "changed outside tests/: $($outside -join ', ')" } }
    $added = @(Get-Content $Patch -Encoding UTF8 | Where-Object { $_ -match '^\+' })
    # The developer's permission is needed for GPU code, so such a test is not run.
    if ($added -match 'Category",\s*"Gpu|Cuda|OpenCL') { return @{ outcome = 'gpu-test'; detail = 'the added test names the GPU; not run' } }
    # A test that reads source files as text proves nothing about behavior. Only the model's added lines count,
    # so an existing test that reads src (a label or spelling check) is not flagged.
    $reads = $added -match 'File\.(ReadAll|Open|OpenText|OpenRead)|Directory\.(GetFiles|EnumerateFiles)|StreamReader'
    $names = $added -match '(^|["''/\\@])src(["''/\\]|\b)'
    if ($reads -and $names) {
        return @{ outcome = 'reads-source'; detail = 'the added test reads files under src as text (File.ReadAllText and the like); that does not show behavior. Write a test that calls the code and asserts on what it does or returns' }
    }
    $methods = @($added | ForEach-Object { if ($_ -match '^\+\s*public\s+(?:async\s+)?(?:void|Task|ValueTask)\s+(\w+)\s*[(<]') { $Matches[1] } })
    if (-not $methods) { return @{ outcome = 'no-new-test'; detail = 'no new test method' } }
    @{ tests = $methods }
}

function Get-TestVerdict($check, [string[]]$methods, [string]$SanBase, [string]$Project) {
    $v = @{ check = $check; tests = $methods }
    $new = @($check.Failures | Where-Object { $methods -contains $_.Method })
    $others = @($check.Failures | Where-Object { $methods -notcontains $_.Method })
    if ($others) {
        $known = @(Get-Baseline $SanBase $Project)
        $v.baseline_failures = @($others | Where-Object { $known -contains $_.Name } | ForEach-Object { $_.Name })
        $others = @($others | Where-Object { $known -notcontains $_.Name })
    }
    $thrown = @($new | Where-Object { $_.Message -match '^[\w.`+]+(Exception|Error)\s*:' })
    $v.outcome, $v.detail = if ($check.BuildFailed) { 'build-failed', 'it does not build' }
        elseif ($check.FormatFailed) { 'format-failed', 'dotnet format --verify-no-changes fails' }
        elseif (-not $new -and ($others -or $check.Exit -ne 0) -and -not $v.baseline_failures) { 'other-tests-failed', 'the new test does not fail, something else does' }
        elseif (-not $new) { 'test-passes', 'the new test passes, so it does not show the bug' }
        elseif ($thrown) { 'not-assertion', "the new test throws instead of failing an assertion: $($thrown[0].Message)" }
        elseif ($others) { 'other-tests-failed', "other tests fail too: $(@($others | ForEach-Object { $_.Name }) -join ', ')" }
        else { 'verified', "fails on an assertion: $($new[0].Name): $($new[0].Message)" }
    $v
}

function Test-NewTest([string]$Worktree, [string]$SanBase, [string]$Project, [string[]]$Changed, [string]$Patch) {
    $screen = Get-TestScreen $Changed $Patch
    if ($screen.outcome) { return $screen }
    Get-TestVerdict (Invoke-Check $Worktree $Project) $screen.tests $SanBase $Project
}

function Set-Verdict($record, $v, [string]$Project, [string]$Name) {
    $record.outcome = $v.outcome
    $record.detail = $v.detail
    $record.project = $Project
    if ($v.tests) { $record.tests = $v.tests }
    if ($v.baseline_failures) { $record.baseline_failures = $v.baseline_failures }
    if ($v.check) {
        $record.check_output = Join-Path $Out "answers\$Name.check.txt"
        [IO.File]::WriteAllText($record.check_output, (@($v.check.Lines) -join "`n"), $utf8)
    }
}

function Save-Record($record, [string]$key) {
    $script:errorsInARow = if ($record.outcome -eq 'error') { $script:errorsInARow + 1 } else { 0 }
    $json = [pscustomobject]$record | ConvertTo-Json -Compress -Depth 5
    [IO.File]::AppendAllText($results, $json + "`n", $utf8)
    # Read back, so that a new record and a resumed one look the same.
    $records[$key] = $json | ConvertFrom-Json
    Write-Report "between stages; last was $($record.candidate) $($record.stage)"
    Write-Host "qwen-pipeline: $(if ($FindAndTest) { "$($record.candidate) $($record.stage): " })$($record.outcome) in $($record.minutes) min"
    $records[$key]
}

# The check runs in a process of its own, started before the next model run: local-agent's time limit stops only what
# was started after it, so the check is out of its reach.
function Start-Check($Job) {
    $Job.result = Join-Path $Out 'work\check.json'
    Remove-Item $Job.result -ErrorAction SilentlyContinue
    $arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$checkRun`" -Worktree `"$($Job.worktree)`" -Project `"$($Job.project)`"" +
        " -CheckScript `"$CheckScript`" -Result `"$($Job.result)`""
    if ($CheckCommand) { $arguments += " -CheckCommand `"$CheckCommand`"" }
    $info = New-Object Diagnostics.ProcessStartInfo -Property @{ FileName = 'powershell.exe'; Arguments = $arguments
        UseShellExecute = $false; CreateNoWindow = $true; WorkingDirectory = (Get-Location).ProviderPath }
    $Job.started = Get-Date
    $Job.record.check_start = $Job.started.ToString('s')
    $Job.process = [Diagnostics.Process]::Start($info)
    $script:pending = $Job
}

# Waits for the background check, if there is one, and records its test.
function Complete-Check {
    $job = $script:pending
    if (-not $job) { return }
    # In short steps, so that Ctrl+C gets through.
    while (-not $job.process.WaitForExit(500)) { }
    $record = $job.record
    $minutes = 0.0; $overlapped = 0.0
    try {
        if (-not (Test-Path $job.result)) { throw "qwen-pipeline: the check ended without a result (exit $($job.process.ExitCode))." }
        $run = Get-Content $job.result -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($run.error) { throw "qwen-pipeline: the check failed: $($run.error)" }
        $ended = [datetime]$run.ended
        $record.check_end = $ended.ToString('s')
        $minutes = ($ended - $job.started).TotalMinutes
        foreach ($model in $modelRuns) {
            $from = if ($model.start -gt $job.started) { $model.start } else { $job.started }
            $to = if ($model.end -lt $ended) { $model.end } else { $ended }
            if ($to -gt $from) { $overlapped += ($to - $from).TotalMinutes }
        }
        $timer = [Diagnostics.Stopwatch]::StartNew()
        $v = Get-TestVerdict (ConvertTo-Check $run.lines $run.exit) $job.tests $job.sanBase $job.project
        $minutes += $timer.Elapsed.TotalMinutes
        Set-Verdict $record $v $job.project $job.name
    } catch {
        $record.outcome = 'error'
        $record.detail = "$_"
        Write-Host "qwen-pipeline: $_"
    }
    $record.verify_minutes = [Math]::Round($minutes, 2)
    $record.overlapped_minutes = [Math]::Min([Math]::Round($overlapped, 2), $record.verify_minutes)
    $script:pending = $null
    Add-Retry $job.item $job.sanBase (Save-Record $record $job.key)
    # Only its own worktree: this can run while the next run is waiting to be checked.
    Invoke-Git -C $RepoRoot worktree remove --force $job.worktree
    Invoke-Git -C $RepoRoot branch -q -D $job.branch
}

# When the run is broken off: the check is stopped and its test not recorded, so that a resume makes it again.
function Stop-Check {
    $job = $script:pending
    if (-not $job) { return }
    $ErrorActionPreference = 'Continue'
    if (-not $job.process.HasExited) {
        & taskkill.exe /T /F /PID $job.process.Id 2>$null | Out-Null
        $job.process.WaitForExit(10000) | Out-Null
    }
    $script:pending = $null
}

# Stage 4: the test files are as they were and the check passes.
function Test-Fix([string]$Worktree, [string]$SanBase, [string]$Project, [string[]]$Changed, [string[]]$Tests) {
    if (-not $Changed) { return @{ outcome = 'no-change'; detail = 'no file was changed' } }
    $tests = @($Changed | Where-Object { $_ -like 'tests/*' })
    if ($tests) { return @{ outcome = 'tests-changed'; detail = "changed under tests/: $($tests -join ', ')" } }
    $outside = @($Changed | Where-Object { $_ -notlike 'src/*' })
    if ($outside) { return @{ outcome = 'outside-src'; detail = "changed outside src/: $($outside -join ', ')" } }
    $check = Invoke-Check $Worktree $Project
    $v = @{ check = $check }
    $failures = @($check.Failures)
    if ($failures) {
        # The new test is never excused: it fails at the base by design.
        $known = @(Get-Baseline $SanBase $Project)
        $excused = @($failures | Where-Object { $known -contains $_.Name -and $Tests -notcontains $_.Method })
        $v.baseline_failures = @($excused | ForEach-Object { $_.Name })
        $failures = @($failures | Where-Object { $excused -notcontains $_ })
    }
    $v.outcome, $v.detail = if ($check.BuildFailed) { 'build-failed', 'it does not build' }
        elseif ($check.FormatFailed) { 'format-failed', 'dotnet format --verify-no-changes fails' }
        elseif ($failures) { 'tests-failed', "failing: $(@($failures | ForEach-Object { $_.Name }) -join ', ')" }
        elseif ($check.Exit -ne 0 -and -not $v.baseline_failures) { 'check-failed', 'the check fails' }
        else { 'verified', 'the check passes and the test files are unchanged' }
    $v
}

# Runs one stage attempt, or returns the record of the time it was done. $null when the run is to end.
# $Item: phase, candidate, file, base (a real commit), extra (fields copied into the record).
function Invoke-Stage($Item, [string]$Stage, [int]$Attempt, [string]$Prompt, [string]$RunBase, [string]$Project,
    [string]$CleanBase, [string[]]$Tests) {
    $key = "$($Item.phase)|$($Item.candidate)|$Stage|$Attempt"
    if ($records.Contains($key) -and $records[$key].outcome -ne 'error') { return $records[$key] }
    $gpuWait = Wait-Gpu $Item.phase
    if (-not (Test-Continue $Item.phase)) { return $null }

    Write-Host "qwen-pipeline: $($Item.phase) $($Item.candidate) $Stage $Attempt"
    Write-Report "running $($Item.phase) $($Item.candidate) $Stage, try $Attempt, since $(Get-Date -Format 'HH:mm')"
    $name = ("$($Item.candidate)-$Stage-$Attempt" -replace '[^A-Za-z0-9._-]+', '_')
    $record = [ordered]@{ candidate = $Item.candidate; phase = $Item.phase; stage = $Stage; attempt = $Attempt
        file = $Item.file; base = $Item.base; model = $Model; context = $Context; start = (Get-Date -Format 's')
        end = ''; gpu_wait_minutes = $gpuWait; minutes = 0; verify_minutes = 0; outcome = 'error'; detail = ''; timed_out = $false; refused_calls = 0 }
    foreach ($field in $Item.extra.Keys) { $record[$field] = $Item.extra[$field] }
    if ($Stage -eq 'find') { $record.part_lines = Get-PartLength $Item $RunBase }
    $none = Measure-Log ''
    foreach ($field in $none.Keys) { $record[$field] = $none[$field] }
    $run = $null
    $job = $null
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $began = Get-Date
    # The model's words come through a pipe, which Windows PowerShell reads in the console's own code page.
    $encoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = $utf8
        try {
            if ($Stage -eq 'find') {
                $run = Invoke-Find $Item $RunBase
            } else {
                $arguments = @{ Task = $Prompt; Model = $Model; Harness = $Harness; Context = $Context; TimeLimitMinutes = $TimeLimitMinutes
                    RepoRoot = $RepoRoot; Base = $RunBase; ClaudePath = $ClaudePath; CheckScript = $CheckScript }
                if ($Project) { $arguments.Test = @($Project) }
                # The check below is the one that counts; the runner's own would leave the GPU idle.
                if ($FindAndTest) { $arguments.SkipCheck = $true }
                $run = & $Runner @arguments
            }
        } finally { $modelRuns.Add(@{ start = $began; end = (Get-Date) }) }
        $record.minutes = [Math]::Round($timer.Elapsed.TotalMinutes, 2)
        $record.end = Get-Date -Format 's'
        $record.timed_out = [bool]$run.TimedOut
        $record.refused_calls = [int]$run.Refused
        $measures = Measure-Log $run.Log
        foreach ($field in $measures.Keys) { $record[$field] = $measures[$field] }
        if ($run.Log -and (Test-Path $run.Log)) {
            $record.log = Join-Path $Out "logs\$name.jsonl"
            Copy-Item $run.Log $record.log -Force
        }
        $record.answer = Join-Path $Out "answers\$name.txt"
        [IO.File]::WriteAllText($record.answer, "$($run.Result)", $utf8)
        [IO.File]::WriteAllText((Join-Path $Out "answers\$name.prompt.txt"), $(if ($Prompt) { $Prompt } else { 'see qwen-hunt.ps1' }), $utf8)

        $changed = @()
        if ($run.Worktree -and (Test-Path $run.Worktree)) {
            Invoke-Git -C $run.Worktree add -A
            $changed = @(Invoke-Git -C $run.Worktree diff --cached --name-only --no-renames $RunBase)
            if ($changed) {
                $record.patch = Join-Path $Out "patches\$name.patch"
                Invoke-Git -C $run.Worktree diff --cached --binary --no-renames "--output=$($record.patch)" $RunBase
                $record.files_changed = $changed
                $stat = @(Invoke-Git -C $run.Worktree diff --cached --numstat $RunBase | ForEach-Object { , ($_ -split "`t") })
                $record.lines_added = [int]($stat | ForEach-Object { if ($_[0] -ne '-') { [int]$_[0] } } | Measure-Object -Sum).Sum
                $record.lines_removed = [int]($stat | ForEach-Object { if ($_[1] -ne '-') { [int]$_[1] } } | Measure-Object -Sum).Sum
            }
        }

        $answer = "$($run.Result)"
        # These two come from the model's own behavior, so they are results, not faults to try again.
        $fault = if (-not $run.Failed) { $null }
        elseif ($answer -match 'output token maximum') { 'runaway' }
        elseif ($answer -match 'no user query found|prompt is too long') { 'context-full' }
        if ($fault) { $record.model_error = $fault }
        # A test or fix it had already written is still judged.
        $judged = $fault -and $changed -and $Stage -in 'test', 'fix'
        if ($run.TimedOut) {
            $record.outcome = 'timeout'; $record.detail = "stopped after $TimeLimitMinutes minutes"
        } elseif ($fault -and -not $judged) {
            $record.outcome = $fault; $record.detail = $answer
        } elseif ($run.Failed -and -not $judged) {
            $record.detail = $answer
        } elseif ($Stage -eq 'find') {
            $findings = @([regex]::Split($answer, '(?m)^\s*FINDING\s*$') | Select-Object -Skip 1 |
                    ForEach-Object { $_.Trim() } | Where-Object { $_ })
            if ($findings) {
                $taken = 0
                foreach ($r in $records.Values) { if ($r.stage -eq 'find') { $taken += @($r.findings | Where-Object { $_ }).Count } }
                $record.outcome = 'reported'
                $record.findings = $findings
                $record.ids = @(1..$findings.Count | ForEach-Object { "L$($taken + $_)" })
                $record.detail = "$($findings.Count) reported"
            } elseif ($answer -match 'NO BUG') {
                $record.outcome = 'no-bug'
            } else {
                $record.outcome = 'unparsed'; $record.detail = 'neither FINDING nor NO BUG'
            }
        } elseif ($Stage -eq 'verify') {
            $verdicts = [regex]::Matches($answer, '(?im)^\W*VERDICT\W+(NOT[ _]REAL|REAL)\b')
            $record.outcome = if ($verdicts.Count) { $verdicts[$verdicts.Count - 1].Groups[1].Value.ToUpperInvariant() -replace '_', ' ' } else { 'unparsed' }
            if ($changed) { $record.detail = "it changed files in a read-only stage: $($changed -join ', ')" }
            if ($Item.expected) { $record.correct = $record.outcome -eq $Item.expected }
        } elseif ($FindAndTest -and $Stage -eq 'test' -and -not ($screen = Get-TestScreen $changed $record.patch).outcome) {
            Complete-Check   # one at a time
            $job = @{ record = $record; key = $key; name = $name; item = $Item; sanBase = $RunBase; project = $Project
                tests = $screen.tests; worktree = $run.Worktree; branch = $run.Branch }
            Start-Check $job
        } else {
            $record.check_start = Get-Date -Format 's'
            $timer.Restart()
            $v = if ($FindAndTest) { $screen }
            elseif ($Stage -eq 'test') { Test-NewTest $run.Worktree $RunBase $Project $changed $record.patch }
            else { Test-Fix $run.Worktree $CleanBase $Project $changed $Tests }
            $record.verify_minutes = [Math]::Round($timer.Elapsed.TotalMinutes, 2)
            Set-Verdict $record $v $Project $name
        }
    } catch {
        if (-not $record.minutes) { $record.minutes = [Math]::Round($timer.Elapsed.TotalMinutes, 2) }
        if (-not $record.end) { $record.end = Get-Date -Format 's' }
        $record.outcome = 'error'
        $record.detail = "$_"
        Write-Host "qwen-pipeline: $_"
    } finally {
        [Console]::OutputEncoding = $encoding
        Remove-Runs
    }
    # Its record follows when the check has ended.
    if ($job -and $script:pending -eq $job) { return [pscustomobject]@{ outcome = 'checking' } }
    Save-Record $record $key
}

function Get-PartLength($Item, [string]$Commit) {
    if ($Item.candidate -match ' lines (\d+)-(\d+)$') { return [int]$Matches[2] - [int]$Matches[1] + 1 }
    @(Invoke-Git -C $RepoRoot cat-file blob "${Commit}:$($Item.file)").Count
}

function Get-LongPartFailureLines {
    $failed = @($records.Values | Where-Object { $_.stage -eq 'find' -and $_.part_lines -gt $PartLines -and $_.outcome -notin 'reported', 'no-bug' })
    if (-not $failed) { return 'None.' }
    $failed | ForEach-Object { "- $($_.candidate): $($_.part_lines) lines, $($_.outcome), peak context $([int]$_.peak_context)" }
}

# The find stage is qwen-hunt.ps1 on one part, with a runner in between that keeps what local-agent returned.
function Invoke-Find($Item, [string]$RunBase) {
    $capture = Join-Path $Out 'work\find.json'
    $wrapper = Join-Path $Out 'work\find-runner.ps1'
    $huntLog = Join-Path $Out 'work\find.md'
    Remove-Item $capture, $huntLog -ErrorAction SilentlyContinue
    Set-Content $wrapper -Encoding utf8 -Value @"
param(`$Task, `$Model, `$Harness, `$Context, `$TimeLimitMinutes, `$RepoRoot, `$Base, `$ClaudePath)
`$run = & '$($Runner -replace "'", "''")' @PSBoundParameters
`$run | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath '$($capture -replace "'", "''")' -Encoding UTF8
`$run
"@
    # A file named with -Files is hunted however long ago it changed; left to itself, the hunt takes only those of -Since.
    $named = if ($FindAndTest -and $Files) { @{ Files = @($Item.file) } } else { @{} }
    & $hunt @named -Model $Model -Harness $Harness -RepoRoot $RepoRoot -Base $RunBase -Context $Context -TimeLimitMinutes $TimeLimitMinutes `
        -Since $Since -PartLines $PartLines -TailLines $TailLines -Only $Item.candidate -Runner $wrapper -LogPath $huntLog `
        -GpuLock $GpuLock -ProjectDescription $ProjectDescription -StopFile (Join-Path $Out 'work\hunt.stop') -ClaudePath $ClaudePath -WaitSeconds $WaitSeconds -Hours ([Math]::Max($Hours, 1)) | Out-Null
    if (Test-Path $capture) { return Get-Content $capture -Raw -Encoding UTF8 | ConvertFrom-Json }
    $said = if (Test-Path $huntLog) { Get-Content $huntLog -Raw -Encoding UTF8 } else { 'qwen-hunt ran nothing' }
    [pscustomobject]@{ Result = $said; Failed = $true }
}

function Get-Project([string]$File, [string]$Commit) {
    $name = ($File -split '/')[1]
    $candidates = @("$name.Tests")
    foreach ($pattern in $TestProjectMap.Keys) { if ($name -match $pattern) { $candidates += $TestProjectMap[$pattern] } }
    foreach ($candidate in $candidates) {
        Invoke-Git -C $RepoRoot cat-file -e "${Commit}:tests/$candidate/$candidate.csproj"
        if ($LASTEXITCODE -eq 0) { return $candidate }
    }
    if ($DefaultTestProject) { $DefaultTestProject } else { "$name.Tests" }
}

function Get-Rules([string]$File) {
    $path = Join-Path $DataRoot 'Qwen_Rules.md'
    if (-not (Test-Path $path)) { return '' }
    $section = [regex]::Match([IO.File]::ReadAllText($path), '(?ms)^## ' + [regex]::Escape($File) + '[ \t]*\r?$(.*?)(?=^## |\z)')
    $rules = $section.Groups[1].Value.Trim()
    if (-not $rules) { return '' }
    "`nThe program is meant to behave as follows, so none of this is a bug:`n$rules`n"
}

function Get-Feedback($Previous) {
    $text = "`n`nAn earlier attempt at this was rejected: $($Previous.detail)`n"
    if ($Previous.check_output -and (Test-Path $Previous.check_output)) {
        $check = @(Get-Content $Previous.check_output -Encoding UTF8 | Select-Object -Last 30) -join "`n"
        $text += "The check printed:`n$check`n"
    }
    if ($Previous.patch -and (Test-Path $Previous.patch)) {
        $patch = Get-Content $Previous.patch -Raw -Encoding UTF8
        if ($patch.Length -gt 6000) { $patch = $patch.Substring(0, 6000) + "`n(cut short)" }
        $text += "Its changes, which are NOT in your folder; write them again, corrected:`n$patch"
    }
    $text
}

# Stage 2. Returns the record, or $null when the run is to end.
function Invoke-Verify($Item, [string]$SanBase) {
    $rules = if ($Item.phase -eq 'live') { Get-Rules $Item.file } else { '' }
    $prompt = @"
A bug has been reported in $($Item.file), part of $ProjectDescription. Such reports are often wrong: try to refute it. Do not change any file.
$rules
The report:
$($Item.report)

Read the code it names. Use Grep to find every caller that could pass the input it describes, and read what those callers already guard against. It is REAL only if a caller in this program can pass that input and the user would see something wrong.

Answer in exactly this form, and nothing else:
VERDICT: REAL or NOT REAL
REASON: one or two sentences
CALLER: the file and method that pass the input in, or none
"@
    Invoke-Stage $Item 'verify' 1 $prompt $SanBase ''
}

# What -FindAndTest tries again after: the test was not judged on its merits. After 'test-passes' there is no retry:
# without the double check, a passing test is the best sign that the report was false.
$retryOutcomes = 'build-failed', 'format-failed', 'not-assertion', 'no-new-test', 'src-changed', 'reads-source', 'other-tests-failed', 'no-change', 'timeout'

# Stage 3, with one retry. Returns the last test record, or $null when the run is to end.
function Get-TestPrompt($Item, [string]$Project, [string]$Notes) {
    $command = "powershell -NoProfile -File $CheckScript -Only $Project"
    @"
A bug has been reported in $($Item.file), part of $ProjectDescription. Write one failing test that shows it, under tests/$Project/. Change nothing outside tests/ - do not fix the bug.

The report:
$($Item.report)
$Notes
The test must be one new [Fact] or [Theory] method that compiles, and fails on an Assert now because of this bug, and will pass once the bug is fixed. An unhandled exception does not count: if the bug is a crash, use Record.Exception or Record.ExceptionAsync and Assert.Null. It must not use the GPU. Follow the tests already in that project.
Run this to see it fail: $command
Then answer with the name of the test and the failure message.
"@
}

function Invoke-TestStage($Item, [string]$SanBase, [string]$Notes) {
    $project = Get-Project $Item.file $Item.base
    $prompt = Get-TestPrompt $Item $project $Notes
    $record = Invoke-Stage $Item 'test' 1 $prompt $SanBase $project
    if (-not $record) { return $null }
    if ($record.outcome -notin 'verified', 'error') {
        $record = Invoke-Stage $Item 'test' 2 ($prompt + (Get-Feedback $record)) $SanBase $project
        if (-not $record) { return $null }
    }
    $record
}

# -FindAndTest: a test whose outcome earns the one retry waits here to be the next model run.
function Add-Retry($Item, [string]$SanBase, $Record) {
    if ($Record.attempt -eq 1 -and $Record.outcome -in $retryOutcomes) { $retries.Enqueue(@{ item = $Item; sanBase = $SanBase }) }
}

# False when the run is to end; the retries left are found again in the records on resume.
function Invoke-Retries {
    while ($retries.Count) {
        $retry = $retries.Dequeue()
        $item = $retry.item
        try {
            $project = Get-Project $item.file $item.base
            $first = $records["$($item.phase)|$($item.candidate)|test|1"]
            if (-not (Invoke-Stage $item 'test' 2 ((Get-TestPrompt $item $project '') + (Get-Feedback $first)) $retry.sanBase $project)) { return $false }
        } catch {
            Write-Host "qwen-pipeline: $($item.candidate) failed: $_"
            Add-Content (Join-Path $Out 'errors.txt') "$($item.candidate): $_"
        }
    }
    $true
}

# Before a new model run: record a check that has ended, and run what it asks for again.
function Invoke-Due {
    if ($script:pending -and $script:pending.process.HasExited) { Complete-Check }
    Invoke-Retries
}

# -FindAndTest's test stage for one report. False when the run is to end.
function Invoke-OverlappedTest($Item, [string]$SanBase) {
    if (-not (Invoke-Due)) { return $false }
    $project = Get-Project $Item.file $Item.base
    $record = Invoke-Stage $Item 'test' 1 (Get-TestPrompt $Item $project '') $SanBase $project
    if (-not $record) { return $false }
    # A check still running adds its retry when it ends.
    if ($record.outcome -ne 'checking') { Add-Retry $Item $SanBase $record }
    Invoke-Retries
}

# Nothing is left behind: every check is waited for, and the retries it earns are run while the run may go on.
function Complete-Pending {
    while ($true) {
        if ($retries.Count -and (Invoke-Retries)) { continue }
        if (-not $script:pending) { break }
        Complete-Check
    }
}

# Stages 3 and 4, each with one retry. False when the run is to end.
function Invoke-TestAndFix($Item, [string]$SanBase, [string]$Notes) {
    $project = Get-Project $Item.file $Item.base
    $command = "powershell -NoProfile -File $CheckScript -Only $project"
    $record = Invoke-TestStage $Item $SanBase $Notes
    if (-not $record) { return $false }
    if ($record.outcome -ne 'verified') { return $true }

    $withTest = New-TempCommit $SanBase $record.patch "$($Item.candidate) test"
    $prompt = @"
The test $($record.tests -join ', ') in tests/$project/ fails because of a bug in this program. Fix the bug in src/. Do not change anything under tests/.

The report that led to the test, about $($Item.file):
$($Item.report)

Fix the cause, not only the case the test tries. Change as little as you can. Run this until it passes: $command
Then answer with one sentence saying what you changed.
"@
    $tests = @($record.tests)
    $record = Invoke-Stage $Item 'fix' 1 $prompt $withTest $project $SanBase $tests
    if (-not $record) { return $false }
    if ($record.outcome -notin 'verified', 'error') {
        $record = Invoke-Stage $Item 'fix' 2 ($prompt + (Get-Feedback $record)) $withTest $project $SanBase $tests
        if (-not $record) { return $false }
    }
    $true
}

function Invoke-CalibrationPhase {
    if (-not (Test-Path $Calibration)) { return }
    # Windows PowerShell hands a JSON array on as one object, so enumerate it.
    $items = Get-Content $Calibration -Raw -Encoding UTF8 | ConvertFrom-Json
    $entries = @($items | ForEach-Object { $_ })
    $script:practiceItems = $entries.Count
    foreach ($entry in $entries) {
        if (-not (Test-Continue 'calibration')) { break }
        try {
            $base = "$(Invoke-Git -C $RepoRoot rev-parse --verify "$($entry.base)^{commit}")"
            if (-not $base) { throw "no commit $($entry.base)" }
            $extra = @{ expected = $entry.expected }
            if ($entry.fixCommit) { $extra.fix_commit = $entry.fixCommit }
            $item = @{ phase = 'calibration'; candidate = $entry.id; file = $entry.file; base = $base; report = $entry.report
                expected = $entry.expected; extra = $extra }
            $san = New-TempCommit $base '' $entry.id
            if ($entry.kind -eq 'verify') { $null = Invoke-Verify $item $san } else { $null = Invoke-TestAndFix $item $san '' }
        } catch {
            Write-Host "qwen-pipeline: $($entry.id) failed: $_"
            Add-Content (Join-Path $Out 'errors.txt') "$($entry.id): $_"
        }
    }
}

$lengths = @{}

# -FindAndTest: the parts of -Files, in the order given. What was checked on an earlier day does not move a part.
function Get-FilePartsInOrder([string]$Commit) {
    foreach ($file in @($Files | ForEach-Object { ($_ -replace '\\', '/').Trim() } | Where-Object { $_ })) {
        $line = Invoke-Git -C $RepoRoot ls-tree $Commit '--' $file
        if (-not $line) { continue }   # not in the commit
        $blob = (($line -split "`t", 2)[0] -split ' ')[2]
        if (-not $lengths.ContainsKey($blob)) { $lengths[$blob] = @(Invoke-Git -C $RepoRoot cat-file blob $blob).Count }
        $length = $lengths[$blob]
        foreach ($name in Get-PartNames $file $length $PartLines $TailLines) { [pscustomobject]@{ Name = $name; File = $file } }
    }
}

# Parts as qwen-hunt.ps1 cuts them: those its findings have never checked first, then the rest, each by churn.
function Get-Parts([string]$Commit) {
    if ($FindAndTest -and $Files) { return @(Get-FilePartsInOrder $Commit) }
    $counts = @{}
    Invoke-Git -C $RepoRoot log "--since=$Since" --format= --name-only $Commit '--' 'src/*.cs' |
        Where-Object { $_ } | ForEach-Object { $counts[$_] = 1 + $counts[$_] }
    $checked = @(Get-ChildItem (Join-Path $DataRoot 'Qwen_Findings*.md') -ErrorAction SilentlyContinue |
            ForEach-Object { [IO.File]::ReadAllText($_.FullName) }) -join "`n"
    $blobs = @{}
    foreach ($line in Invoke-Git -C $RepoRoot ls-tree -r $Commit '--' src) {
        $head, $path = $line -split "`t", 2
        $blobs[$path] = ($head -split ' ')[2]
    }
    $rest = @()
    foreach ($file in @($counts.Keys | Sort-Object @{ Expression = { $counts[$_] }; Descending = $true }, @{ Expression = { $_ } })) {
        $blob = $blobs[$file]
        if (-not $blob) { continue }   # deleted since
        # Kept: this runs before every part, and there are hundreds of files.
        if (-not $lengths.ContainsKey($blob)) { $lengths[$blob] = @(Invoke-Git -C $RepoRoot cat-file blob $blob).Count }
        $length = $lengths[$blob]
        foreach ($name in Get-PartNames $file $length $PartLines $TailLines) {
            $part = [pscustomobject]@{ Name = $name; File = $file }
            if ($checked.Contains("Checked: $name @ $blob")) { $rest += $part } else { $part }
        }
    }
    $rest
}

function Invoke-LivePhase {
    $tried = @{}
    while (Test-Continue 'live') {
        # Read again each time: the reviewer commits while this runs.
        $head = "$(Invoke-Git -C $RepoRoot rev-parse HEAD)"
        # A part found on an earlier run is finished first; its reports may not all be done.
        $done = @($records.Values | Where-Object { $_.phase -eq 'live' -and $_.stage -eq 'find' -and $_.outcome -ne 'error' })
        $find = $done | Where-Object { -not $tried.ContainsKey($_.candidate) } | Select-Object -First 1
        if ($find) {
            $name = $find.candidate
        } else {
            $part = Get-Parts $head | Where-Object { -not $tried.ContainsKey($_.Name) } | Select-Object -First 1
            if (-not $part) { break }
            $name = $part.Name
        }
        $tried[$name] = $true
        try {
            if (-not $find) {
                $item = @{ phase = 'live'; candidate = $name; file = $part.File; base = $head; extra = @{} }
                if (-not (Invoke-Due)) { return }
                $find = Invoke-Stage $item 'find' 1 '' (New-TempCommit $head '' $name) ''
            }
            if (-not $find -or $find.outcome -ne 'reported') { continue }
            $findings = @($find.findings)
            for ($i = 0; $i -lt $findings.Count; $i++) {
                if (-not (Test-Continue 'live')) { return }
                $item = @{ phase = 'live'; candidate = @($find.ids)[$i]; file = $find.file; base = $find.base; report = $findings[$i]
                    extra = @{ part = $name } }
                try {
                    $san = New-TempCommit $find.base '' $item.candidate
                    if ($FindAndTest) {
                        if (-not (Invoke-OverlappedTest $item $san)) { return }
                        continue
                    }
                    $verdict = Invoke-Verify $item $san
                    if (-not $verdict) { return }
                    $wanted = $verdict.outcome -eq 'REAL'
                    if ($verdict.outcome -eq 'NOT REAL') {
                        $rejected = @($records.Values | Where-Object { $_.phase -eq 'live' -and $_.stage -eq 'verify' -and $_.outcome -eq 'NOT REAL' } |
                                ForEach-Object { $_.candidate })
                        $wanted = ([array]::IndexOf([object[]]$rejected, $item.candidate) + 1) % 4 -eq 0
                    }
                    if ($wanted) {
                        $notes = if ($verdict.outcome -eq 'REAL' -and (Test-Path $verdict.answer)) {
                            "`nA second look at it said:`n$(Get-Content $verdict.answer -Raw -Encoding UTF8)"
                        } else { '' }
                        if (-not (Invoke-TestAndFix $item $san $notes)) { return }
                    }
                } catch {
                    Write-Host "qwen-pipeline: $($item.candidate) failed: $_"
                    Add-Content (Join-Path $Out 'errors.txt') "$($item.candidate): $_"
                }
            }
        } catch {
            Write-Host "qwen-pipeline: $name failed: $_"
            Add-Content (Join-Path $Out 'errors.txt') "${name}: $_"
        }
    }
}

function Get-Median($Values) {
    $sorted = @($Values | Sort-Object)
    if (-not $sorted) { return 0 }
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$middle] }
    ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

# What a candidate is about, in one line: the hunt's SUMMARY, or for a practice item the method it names.
function Get-Summary([string]$Candidate) {
    foreach ($find in @($records.Values | Where-Object { $_.stage -eq 'find' -and $_.ids })) {
        $i = [array]::IndexOf([object[]]@($find.ids), $Candidate)
        if ($i -ge 0) { return [regex]::Match("$(@($find.findings)[$i])", '(?m)^SUMMARY:[ \t]*(.+?)\s*$').Groups[1].Value }
    }
    if ($practiceReports.ContainsKey($Candidate)) { return [regex]::Match($practiceReports[$Candidate], '(?m)^METHOD:[ \t]*(.+?)\s*$').Groups[1].Value }
    ''
}

function Get-ReviewLines([string]$Phase) {
    $all = @($records.Values)
    foreach ($test in @($all | Where-Object { $_.phase -eq $Phase -and $_.stage -eq 'test' -and $_.outcome -eq 'verified' })) {
        $verdict = $all | Where-Object { $_.candidate -eq $test.candidate -and $_.stage -eq 'verify' } | Select-Object -Last 1
        $fix = $all | Where-Object { $_.candidate -eq $test.candidate -and $_.stage -eq 'fix' } | Select-Object -Last 1
        if ($FindAndTest) { $verdict = $null }
        $summary = Get-Summary $test.candidate
        "- $($test.candidate)$(if ($summary) { ": $summary" })"
        $line = "  - $($test.file), base $($test.base.Substring(0, 8))"
        if ($verdict) { $line += ", double check: $($verdict.outcome)" }
        if ($test.fix_commit) { $line += ", compare with fix commit $($test.fix_commit)" }
        $line
        "  - test: $(Split-Path -Leaf $test.patch)"
        if ($FindAndTest) { '  - Floyd:'; continue }
        if (-not $fix) { '  - fix: not tried yet' }
        elseif ($fix.outcome -eq 'verified') { "  - fix (verified): $(Split-Path -Leaf $fix.patch)" }
        else { "  - fix: not verified ($($fix.outcome))$(if ($fix.patch) { " $(Split-Path -Leaf $fix.patch)" })" }
    }
}

# -FindAndTest: every live report, with the last test record it has (or $null).
function Get-ReportRows {
    $all = @($records.Values)
    foreach ($find in @($all | Where-Object { $_.phase -eq 'live' -and $_.stage -eq 'find' -and $_.ids })) {
        foreach ($id in @($find.ids)) {
            [pscustomobject]@{ Id = $id; File = $find.file
                Test = @($all | Where-Object { $_.candidate -eq $id -and $_.stage -eq 'test' -and $_.outcome -ne 'error' } | Select-Object -Last 1)[0] }
        }
    }
}

function Get-FindAndTestLines {
    $rows = @(Get-ReportRows)
    $verified = @($rows | Where-Object { $_.Test -and $_.Test.outcome -eq 'verified' })
    foreach ($group in @($rows | Where-Object { $_.Test } | Group-Object { $_.Test.outcome })) { "- test stage, final outcome $($group.Name): $($group.Count)" }
    "- reports with a verified test: $($verified.Count) of $($rows.Count)"
}

function Get-UnverifiedLines {
    foreach ($row in @(Get-ReportRows | Where-Object { -not $_.Test -or $_.Test.outcome -ne 'verified' })) {
        $why = if (-not $row.Test) { 'not tested' }
        elseif ($row.Test.outcome -eq 'test-passes') { 'test-passes (likely not real)' }
        else { $row.Test.outcome }
        "- $($row.Id): $(Get-Summary $row.Id) ($($row.File); $why)"
    }
}

# One round of the loop in numbers; what Floyd does with the reports is filled in by whoever runs the round.
function Get-LoopTable {
    $all = @($records.Values | Where-Object { $_.phase -eq 'live' })
    $finds = @($all | Where-Object { $_.stage -eq 'find' -and $_.outcome -ne 'error' })
    $tests = @($all | Where-Object { $_.stage -eq 'test' -and $_.outcome -ne 'error' })
    $rows = @(Get-ReportRows)
    $verified = @($rows | Where-Object { $_.Test -and $_.Test.outcome -eq 'verified' }).Count
    $passing = @($rows | Where-Object { $_.Test -and $_.Test.outcome -eq 'test-passes' }).Count
    '', '## Loop table', '', '| Number | Value |', '|---|---|',
    "| Parts hunted | $($finds.Count) |",
    "| Reports found | $($rows.Count) |",
    "| Verified failing tests | $verified |",
    "| Reports whose test passes (likely not real) | $passing |",
    "| Reports with no verified test | $($rows.Count - $verified) |",
    ('| Model minutes, find | {0:0.0} |' -f ($finds | Measure-Object minutes -Sum).Sum),
    ('| Model minutes, test | {0:0.0} |' -f ($tests | Measure-Object minutes -Sum).Sum),
    ('| Check minutes | {0:0.0} |' -f ($tests | Measure-Object verify_minutes -Sum).Sum),
    ('| Check minutes beside a model run | {0:0.0} |' -f ($tests | ForEach-Object { [double]$_.overlapped_minutes } | Measure-Object -Sum).Sum),
    ('| Minutes waiting for the GPU | {0:0.0} |' -f ($all | Measure-Object gpu_wait_minutes -Sum).Sum),
    '| Floyd: real / checked, fixes committed, tokens per fix | filled in by hand |'
}

function Write-Report([string]$Status) {
    $all = @($records.Values)
    $used = ($earlier + $clock.Elapsed.TotalMinutes) / 60
    $now = 'Status: {0}. Time used {1:0.0} of {2} h ({3:0.0} h left).' -f $Status, $used, $Hours, [Math]::Max($Hours - $used, 0)
    if ($practiceItems) {
        $started = @($all | Where-Object { $_.phase -eq 'calibration' } | ForEach-Object { $_.candidate } | Select-Object -Unique).Count
        $now += " Practice items with a result: $started of $practiceItems."
    }
    $lines = @('# Qwen pipeline', '', "$Model, context $Context. Updated $(Get-Date -Format 'yyyy-MM-dd HH:mm'). Records: results.jsonl.", '', $now, '',
        "To stop after the current stage: make the file $stopFile", '', '## Stages', '',
        '| Phase | Stage | Attempts | Median min | Total min | Check min | Outcomes |',
        '|---|---|---|---|---|---|---|')
    $behavior = @('', '## What the model did', '', '| Phase | Stage | Median peak context | Median tool calls | Repeated calls | Refused | Timed out |',
        '|---|---|---|---|---|---|---|')
    foreach ($phase in 'calibration', 'live') {
        foreach ($stage in 'find', 'verify', 'test', 'fix') {
            $set = @($all | Where-Object { $_.phase -eq $phase -and $_.stage -eq $stage })
            if (-not $set) { continue }
            $outcomes = @($set | Group-Object outcome | ForEach-Object { "$($_.Name) $($_.Count)" }) -join ', '
            $lines += '| {0} | {1} | {2} | {3:0.0} | {4:0.0} | {5:0.0} | {6} |' -f $phase, $stage, $set.Count,
            (Get-Median ($set | ForEach-Object { $_.minutes })), ($set | Measure-Object minutes -Sum).Sum,
            ($set | Measure-Object verify_minutes -Sum).Sum, $outcomes
            $behavior += '| {0} | {1} | {2:0} | {3:0} | {4} | {5} | {6} |' -f $phase, $stage,
            (Get-Median ($set | ForEach-Object { $_.peak_context })), (Get-Median ($set | ForEach-Object { $_.tool_calls })),
            [int]($set | Measure-Object repeated_calls -Sum).Sum, [int]($set | Measure-Object refused_calls -Sum).Sum,
            @($set | Where-Object { $_.timed_out }).Count
        }
    }
    $lines += $behavior

    $lines += '', '## Pass rates', ''
    foreach ($stage in $(if ($FindAndTest) { @('test') } else { @('test', 'fix') })) {
        $set = @($all | Where-Object { $_.stage -eq $stage -and $_.outcome -ne 'error' })
        $tried = @($set | Where-Object { $_.attempt -eq 1 }).Count
        $first = @($set | Where-Object { $_.attempt -eq 1 -and $_.outcome -eq 'verified' }).Count
        $second = @($set | Where-Object { $_.attempt -eq 2 -and $_.outcome -eq 'verified' }).Count
        $lines += "- $stage verified: $($first + $second) of $tried ($first at once, $second on the retry)"
    }
    if ($FindAndTest) { $lines += Get-FindAndTestLines }
    $checked = @($all | Where-Object { $_.phase -eq 'live' -and $_.stage -eq 'verify' })
    if (-not $FindAndTest) { $lines += "- live reports: $($checked.Count) double-checked, $(@($checked | Where-Object { $_.outcome -eq 'REAL' }).Count) called REAL" }
    $known = @($all | Where-Object { $_.phase -eq 'calibration' -and $_.stage -eq 'verify' -and $_.outcome -ne 'error' })
    if (-not $FindAndTest) { foreach ($pair in @(@('REAL', 'real bugs called REAL'), @('NOT REAL', 'false reports called NOT REAL'))) {
        $set = @($known | Where-Object { $_.expected -eq $pair[0] })
        $lines += "- calibration, $($pair[1]): $(@($set | Where-Object { $_.correct }).Count) of $($set.Count)"
    } }
    $rejected = @($all | Where-Object { $_.phase -eq 'live' -and $_.stage -eq 'verify' -and $_.outcome -eq 'NOT REAL' } | ForEach-Object { $_.candidate })
    $anyway = @($all | Where-Object { $_.stage -eq 'test' -and $rejected -contains $_.candidate })
    if (-not $FindAndTest) { $lines += "- rejected reports tested anyway: $(@($anyway | Where-Object { $_.attempt -eq 1 }).Count), of which got a verified test: $(@($anyway | Where-Object { $_.outcome -eq 'verified' }).Count)" }

    $missed = @($known | Where-Object { $_.expected -and -not $_.correct } |
            ForEach-Object { "$($_.candidate) (said $($_.outcome), known $($_.expected))" })
    if ($missed) { $lines += "- practice double checks that disagreed: $($missed -join ', ')" }

    $lines += '', '## Ready for review', '',
    "New bugs only. Patches are in $(Join-Path $Out 'patches'), against the base commit; the fix patch goes on top of the test patch (git apply). Only the named test project was checked, not the whole solution.", ''
    $lines += @(Get-ReviewLines 'live')
    if ($FindAndTest) {
        $lines += '', '## Reports without a verified test', ''
        $lines += @(Get-UnverifiedLines)
        $lines += Get-LoopTable
    } else {
        $lines += '', '## Practice patches (known bugs, not for commit)', ''
        $lines += @(Get-ReviewLines 'calibration')
        $lines += '', '## Called REAL, without a verified test', ''
        foreach ($verdict in @($all | Where-Object { $_.phase -eq 'live' -and $_.stage -eq 'verify' -and $_.outcome -eq 'REAL' })) {
            if ($all | Where-Object { $_.candidate -eq $verdict.candidate -and $_.stage -eq 'test' -and $_.outcome -eq 'verified' }) { continue }
            $lines += "- $($verdict.candidate): $(Get-Summary $verdict.candidate) ($($verdict.file); $(Split-Path -Leaf $verdict.answer) in answers)"
        }
    }
    $lines += '', "## Failed hunts on parts over $PartLines lines", ''
    $lines += @(Get-LongPartFailureLines)
    $errors = @($all | Where-Object { $_.outcome -eq 'error' })
    if ($errors) {
        $lines += '', '## Errors (tried again on resume)', ''
        $lines += @($errors | ForEach-Object { "- $($_.candidate) $($_.stage): $($_.detail)" })
    }
    # A reader holding the file open must not end the run.
    try { [IO.File]::WriteAllText((Join-Path $Out 'report.md'), ($lines -join "`n") + "`n", $utf8) }
    catch { Write-Host "qwen-pipeline: report.md not written: $_" }
}

Write-Host "qwen-pipeline: output in $Out"
Write-Host "qwen-pipeline: to stop after the current stage, make the file $stopFile"
try {
    if (-not $FindAndTest) { Invoke-CalibrationPhase }
    Invoke-LivePhase
    Complete-Pending
} finally {
    Stop-Check
    Remove-Runs
    Write-Report 'finished'
}
if ($errorsInARow -ge 3) { Write-Host 'qwen-pipeline: ended after 3 errors in a row; see report.md' }
Write-Host "qwen-pipeline: finished. Report: $(Join-Path $Out 'report.md')"
