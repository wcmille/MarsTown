# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/qwen-pipeline.Tests.ps1"  (Pester 3)
# Stand-ins take the place of local-agent.ps1 and check.ps1, so no model is loaded and nothing is built.
$script = Join-Path $PSScriptRoot 'qwen-pipeline.ps1'

$fakeRunner = @'
param($Task, $Model, $Harness, $Context, $TimeLimitMinutes, $RepoRoot, $Base, $ClaudePath, $Test, $CheckScript, [switch]$SkipCheck)
$dir = Split-Path -Parent $PSCommandPath
Add-Content (Join-Path $dir 'checkscripts.txt') "$CheckScript"
$stage = if ($Task -match 'Find bugs in') { 'find' } elseif ($Task -match 'try to refute') { 'verify' }
    elseif ($Task -match 'Write one failing test') { 'test' } else { 'fix' }
$name = [guid]::NewGuid().ToString('N')
$wt = Join-Path $dir "wt\$name"
git -C $RepoRoot worktree add -q -b "local-agent/$name" $wt $Base 2>$null
$seen = @('Qwen_Findings', 'Qwen_Triage', 'agents\Quality_CSharp_Notes_Floyd') | Where-Object { Test-Path (Join-Path $wt "docs\$_.md") }
Add-Content (Join-Path $dir 'calls.txt') "$stage|$($seen -join ',')|$Test|$Harness"
Add-Content (Join-Path $dir 'skips.txt') "$stage|$SkipCheck"
$checker = Join-Path $wt $(if ($CheckScript) { $CheckScript } else { 'tools/check.ps1' })
if (Test-Path $checker) { Add-Content (Join-Path $dir 'checkers.txt') (Get-Content $checker -TotalCount 1) }
$n = @(Get-Content (Join-Path $dir 'calls.txt') | Where-Object { $_ -like "$stage|*" }).Count
[IO.File]::WriteAllText((Join-Path $dir "$stage-$n.txt"), $Task)
if ($env:FAKE_PEEK -and (Test-Path $env:FAKE_PEEK)) { Copy-Item $env:FAKE_PEEK (Join-Path $dir "peek-$stage.md") }
if ($env:FAKE_RUN_SECONDS -and $stage -eq 'test') { Start-Sleep -Seconds ([int]$env:FAKE_RUN_SECONDS) }
if ($env:FAKE_THROW -eq "$stage$n") { throw 'fake runner broke' }
$stopAt = if ($env:FAKE_STOP_AT) { $env:FAKE_STOP_AT } else { 'find:1' }
if ($env:FAKE_STOP -and "${stage}:$n" -eq $stopAt) { Set-Content $env:FAKE_STOP x }
$answer = 'done'
if ($stage -eq 'find') {
    $count = if ($env:FAKE_FINDINGS) { [int]$env:FAKE_FINDINGS } else { 1 }
    $answer = if ($Task -match 'Busy') { (1..$count | ForEach-Object { "FINDING`nSUMMARY: thing $_`nMETHOD: M$_" }) -join "`n`n" } else { 'NO BUG' }
}
if ($stage -eq 'verify') {
    $verdict = if ($env:FAKE_VERDICT) { $env:FAKE_VERDICT } else { 'REAL' }
    $answer = "VERDICT: $verdict`nREASON: because`nCALLER: src/x.cs Y"
}
if ($stage -eq 'test') {
    Set-Content (Join-Path $wt 'tests\Starcross.Core.Tests\NewTests.cs') "[Fact]`npublic void Shows_the_bug() { }"
    if ($env:FAKE_TEST_READS_SRC -and $n -eq 1) {
        Set-Content (Join-Path $wt 'tests\Starcross.Core.Tests\NewTests.cs') "[Fact]`npublic void Shows_the_bug() { var t = File.ReadAllText(Path.Combine(root, `"src`", `"Starcross.Core`", `"Busy.cs`")); }"
    }
    if ($env:FAKE_TEST_TOUCHES_SRC -and $n -eq 1) { Add-Content (Join-Path $wt 'src\Starcross.Core\Busy.cs') '// touched' }
}
if ($stage -eq 'fix') {
    Add-Content (Join-Path $wt 'src\Starcross.Core\Busy.cs') $(if ($env:FAKE_FIX_USELESS) { '// no help' } else { '// fixed' })
    if ($env:FAKE_FIX_TOUCHES_TESTS) { Add-Content (Join-Path $wt 'tests\Starcross.Core.Tests\NewTests.cs') '// weakened' }
}
$log = Join-Path $dir "$name.jsonl"
Set-Content $log @(
    '{"type":"assistant","message":{"id":"a","content":[{"type":"tool_use","id":"t1","name":"Read","input":{"file_path":"x"}}],"usage":{"input_tokens":100,"cache_read_input_tokens":50,"output_tokens":5}}}'
    '{"type":"assistant","message":{"id":"b","content":[{"type":"tool_use","id":"t2","name":"Read","input":{"file_path":"x"}}],"usage":{"input_tokens":900,"cache_creation_input_tokens":10,"output_tokens":20}}}'
    '{"type":"result","num_turns":3,"usage":{"input_tokens":1000,"cache_read_input_tokens":50,"output_tokens":25}}')
$failed = $env:FAKE_FAIL -eq "$stage$n"
if ($failed) { $answer = $env:FAKE_FAIL_SAYS }
[pscustomobject]@{ Result = $answer; Failed = $failed; TimedOut = $false; Refused = 2; Minutes = 1.5
    Branch = "local-agent/$name"; Worktree = $wt; Log = $log }
'@

$fakeCheck = @'
param($Worktree, $Project)
$dir = Split-Path -Parent $PSCommandPath
$checks = Join-Path $dir 'checks.txt'
$n = @(Get-Content $checks -ErrorAction SilentlyContinue | Where-Object { $_ -like 'start *' }).Count + 1
Add-Content $checks "start $n"
# FAKE_HOLD=<stage>:<count> holds the first check until that model stage has started, so that the two must overlap.
if ($env:FAKE_HOLD -and $n -eq 1) {
    $stage, $count = $env:FAKE_HOLD -split ':'
    $until = (Get-Date).AddSeconds(20)
    do {
        $started = @(Get-Content (Join-Path $dir 'calls.txt') -ErrorAction SilentlyContinue | Where-Object { $_ -like "$stage|*" }).Count -ge [int]$count
        if (-not $started) { Start-Sleep -Milliseconds 200 }
    } until ($started -or (Get-Date) -gt $until)
    Add-Content (Join-Path $dir 'beside.txt') $(if ($started) { 'beside' } else { 'alone' })
    # Long enough for that stage to end and clean up its worktrees.
    Start-Sleep -Seconds 3
}
if ($env:FAKE_CHECK_SECONDS) { Start-Sleep -Seconds ([int]$env:FAKE_CHECK_SECONDS) }
Add-Content $checks "end $n"
$test = Test-Path (Join-Path $Worktree 'tests\Starcross.Core.Tests\NewTests.cs')
$fixed = (Get-Content (Join-Path $Worktree 'src\Starcross.Core\Busy.cs') -Raw) -match '// fixed'
if ($test -and $env:FAKE_CHECK -eq 'compile') { 'build: exit 1  (log x)'; exit 1 }
'build: exit 0  (log x)'
if ($test -and -not $fixed -and $env:FAKE_CHECK -ne 'passes') {
    $message = if ($env:FAKE_CHECK -eq 'throws') { 'System.InvalidOperationException : boom' } else { 'Assert.Equal() Failure: Values differ' }
    "  FAILING Starcross.Core.Tests.NewTests.Shows_the_bug: $message"
    'tests: exit 1  (log x)'
    exit 1
}
'check: ok'
exit 0
'@

Describe 'qwen-pipeline' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("qwen-pipeline-test-" + [guid]::NewGuid())
        $repo = Join-Path $dir 'repo'
        foreach ($folder in 'src\Starcross.Core', 'tests\Starcross.Core.Tests', 'docs\agents') {
            New-Item -ItemType Directory -Path (Join-Path $repo $folder) -Force | Out-Null
        }
        git -C $repo init -q
        git -C $repo checkout -q -b main
        git -C $repo config core.autocrlf false
        git -C $repo config user.name t
        git -C $repo config user.email t@t
        Set-Content (Join-Path $repo 'tests\Starcross.Core.Tests\Starcross.Core.Tests.csproj') '<Project />'
        Set-Content (Join-Path $repo 'docs\Qwen_Triage.md') 'SECRET-VERDICT'
        Set-Content (Join-Path $repo 'docs\agents\Quality_CSharp_Notes_Floyd.md') 'SECRET-VERDICT'
        Set-Content (Join-Path $repo '.gitignore') 'dev_tools/'
        function Save-Change([string]$Name) {
            Add-Content (Join-Path $repo "src\Starcross.Core\$Name") "// $([guid]::NewGuid())"
            git -C $repo add -A
            git -C $repo commit -q -m $Name
        }
        Save-Change 'Quiet.cs'
        Save-Change 'Busy.cs'
        Save-Change 'Busy.cs'
        $runner = Join-Path $dir 'fake-runner.ps1'
        $check = Join-Path $dir 'fake-check.ps1'
        Set-Content $runner $fakeRunner -Encoding utf8
        Set-Content $check $fakeCheck -Encoding utf8
        $out = Join-Path $dir 'out'
        $data = Join-Path $dir 'data'
        function Invoke-Pipeline([hashtable]$More = @{}) {
            $all = @{ Model = 'some:7b'; Harness = 'claude'; RepoRoot = $repo; DataRoot = $data; Runner = $runner; CheckCommand = $check; Out = $out
                WaitSeconds = 1; Calibration = (Join-Path $dir 'none.json'); ClaudePath = 'claude' }
            foreach ($key in $More.Keys) { $all[$key] = $More[$key] }
            & $script @all | Out-Null
        }
        function Get-Records {
            $file = Join-Path $out 'results.jsonl'
            if (Test-Path $file) { @(Get-Content $file -Encoding UTF8 | ForEach-Object { $_ | ConvertFrom-Json }) } else { @() }
        }
        function Get-Stages { @(Get-Records | ForEach-Object { "$($_.candidate):$($_.stage)$($_.attempt)=$($_.outcome)" }) -join '; ' }
        function Get-Calls { $f = Join-Path $dir 'calls.txt'; if (Test-Path $f) { @(Get-Content $f) } else { @() } }
    }
    AfterEach {
        Get-ChildItem env:FAKE_* | ForEach-Object { Remove-Item "env:$($_.Name)" }
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'takes a finding through all four stages and keeps the patches' {
        Invoke-Pipeline
        Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:verify1=REAL; L1:test1=verified; L1:fix1=verified; src/Starcross.Core/Quiet.cs:find1=no-bug'
        $records = Get-Records
        $testRecord = $records | Where-Object { $_.stage -eq 'test' }
        $fixRecord = $records | Where-Object { $_.stage -eq 'fix' }
        (Get-Content $testRecord.patch -Raw) | Should Match 'NewTests\.cs'
        (Get-Content $testRecord.patch -Raw) | Should Not Match 'Qwen_Triage'
        (Get-Content $fixRecord.patch -Raw) | Should Match '\+// fixed'
        (Get-Content $fixRecord.patch -Raw) | Should Not Match 'NewTests'
        (Get-Content (Join-Path $out 'report.md') -Raw) | Should Match "(?s)Ready for review.*L1.*$([regex]::Escape((Split-Path -Leaf $fixRecord.patch)))"
    }

    It 'records what the run cost, from its log' {
        Invoke-Pipeline
        $r = @(Get-Records)[1]
        $r.input_tokens | Should Be 1050
        $r.output_tokens | Should Be 25
        $r.peak_context | Should Be 930
        $r.tool_calls | Should Be 2
        $r.repeated_calls | Should Be 1
        $r.refused_calls | Should Be 2
        $r.base | Should Be (git -C $repo rev-parse HEAD)
        $r.log | Should Exist
    }

    It 'hides the earlier verdicts from the model and removes its worktrees and branches' {
        Invoke-Pipeline
        @(Get-Calls | Where-Object { ($_ -split '\|')[1] }).Count | Should Be 0
        @(git -C $repo branch --list 'local-agent/*').Count | Should Be 0
        @(git -C $repo worktree list).Count | Should Be 1
        @(git -C $repo status --porcelain).Count | Should Be 0
    }

    It 'calibrates first, never tells the model the known answer, and reports the accuracy' {
        $head = git -C $repo rev-parse HEAD
        $json = Join-Path $dir 'calibration.json'
        @(
            @{ id = 'C1'; kind = 'verify'; file = 'src/Starcross.Core/Busy.cs'; base = $head; report = 'METHOD: One'; expected = 'REAL' }
            @{ id = 'C2'; kind = 'verify'; file = 'src/Starcross.Core/Busy.cs'; base = $head; report = 'METHOD: Two'; expected = 'NOT REAL' }
            @{ id = 'C3'; kind = 'fix'; file = 'src/Starcross.Core/Busy.cs'; base = $head; report = 'METHOD: Three'; expected = 'REAL'; fixCommit = 'abc1234feed' }
        ) | ConvertTo-Json | Set-Content $json
        Invoke-Pipeline @{ Calibration = $json }
        (Get-Stages) | Should Match '^C1:verify1=REAL; C2:verify1=REAL; C3:test1=verified; C3:fix1=verified; src/'
        $prompts = (Get-ChildItem $dir -Filter '*-*.txt' | ForEach-Object { Get-Content $_.FullName -Raw }) -join "`n"
        $prompts | Should Not Match 'abc1234feed|NOT REAL[^\r\n]*expected|SECRET-VERDICT'
        @(Get-Records)[0].correct | Should Be $true
        @(Get-Records)[1].correct | Should Be $false
        $report = Get-Content (Join-Path $out 'report.md') -Raw
        $report | Should Match 'real bugs called REAL: 1 of 1'
        $report | Should Match 'false reports called NOT REAL: 0 of 1'
        $report | Should Match 'abc1234feed'
    }

    It 'says in the report where the run stands, while a stage runs and at the end' {
        $env:FAKE_PEEK = Join-Path $out 'report.md'
        Invoke-Pipeline
        (Get-Content (Join-Path $dir 'peek-test.md') -Raw) | Should Match '(?m)^Status: running live L1 test, try 1, since \d\d:\d\d\. Time used \d+\.\d of 8 h'
        (Get-Content (Join-Path $out 'report.md') -Raw) | Should Match '(?m)^Status: finished\. Time used'
    }

    It 'lists live patches for review with what each bug is, apart from the practice patches' {
        $json = Join-Path $dir 'calibration.json'
        @(@{ id = 'C3'; kind = 'fix'; file = 'src/Starcross.Core/Busy.cs'; base = 'HEAD'; report = 'METHOD: Three'; expected = 'REAL' }) |
            ConvertTo-Json | Set-Content $json
        Invoke-Pipeline @{ Calibration = $json }
        $report = Get-Content (Join-Path $out 'report.md') -Raw
        $ready = [regex]::Match($report, '(?s)## Ready for review.*?(?=\n## )').Value
        $ready | Should Match '- L1: thing 1'
        $ready | Should Not Match '(?m)^- C3:'
        $report | Should Match '(?s)## Practice patches.*- C3: Three'
        $report | Should Not Match ([regex]::Escape((Join-Path $out 'patches\')) + 'L1')
    }

    It 'names the practice double checks that disagreed with the known answer' {
        $json = Join-Path $dir 'calibration.json'
        @(@{ id = 'C2'; kind = 'verify'; file = 'src/Starcross.Core/Busy.cs'; base = 'HEAD'; report = 'METHOD: Two'; expected = 'NOT REAL' }) |
            ConvertTo-Json | Set-Content $json
        Invoke-Pipeline @{ Calibration = $json }
        (Get-Content (Join-Path $out 'report.md') -Raw) | Should Match 'disagreed: C2 \(said REAL, known NOT REAL\)'
    }

    It 'stops calibrating at its own limit and goes on with the live phase' {
        $json = Join-Path $dir 'calibration.json'
        @(@{ id = 'C1'; kind = 'verify'; file = 'src/Starcross.Core/Busy.cs'; base = 'HEAD'; report = 'x'; expected = 'REAL' }) |
            ConvertTo-Json | Set-Content $json
        Invoke-Pipeline @{ Calibration = $json; CalibrationHours = 0 }
        (Get-Stages) | Should Match '^src/'
    }

    It 'rejects a test stage that changes src, and retries once with the reason' {
        $env:FAKE_TEST_TOUCHES_SRC = '1'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:test1=src-changed; L1:test2=verified; L1:fix1=verified'
        (Get-Content (Join-Path $dir 'test-2.txt') -Raw) | Should Match 'src/Starcross\.Core/Busy\.cs'
    }

    It 'rejects a new test that reads files under src, and retries once saying to write a behavior test' {
        $env:FAKE_TEST_READS_SRC = '1'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:test1=reads-source; L1:test2=verified; L1:fix1=verified'
        $retry = Get-Content (Join-Path $dir 'test-2.txt') -Raw
        $retry | Should Match 'reads files under src'
        $retry | Should Match 'behavio'
    }

    It 'does not flag a behavior test, or an existing test in the repo that reads src' {
        $existing = Join-Path $repo 'tests\Starcross.Core.Tests\Existing.cs'
        Set-Content $existing '[Fact] public void Label() { File.ReadAllText(Path.Combine(root, "src", "A.cs")); }'
        git -C $repo add -A
        git -C $repo commit -q -m existing
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:test1=verified'
        (Get-Stages) | Should Not Match 'reads-source'
    }

    It 'tells a compile error from a failing assertion, and stops after two attempts' {
        $env:FAKE_CHECK = 'compile'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:test1=build-failed; L1:test2=build-failed; src/'
        (Get-Content (Join-Path $dir 'test-2.txt') -Raw) | Should Match 'build: exit 1'
    }

    It 'does not take an unhandled exception for a failing assertion' {
        $env:FAKE_CHECK = 'throws'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:test1=not-assertion'
    }

    It 'does not take a passing test for a failing one' {
        $env:FAKE_CHECK = 'passes'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:test1=test-passes'
    }

    It 'does not take a fix that leaves the new test failing for a good one' {
        $env:FAKE_FIX_USELESS = '1'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:fix1=tests-failed; L1:fix2=tests-failed'
    }

    It 'rejects a fix that changes the test' {
        $env:FAKE_FIX_TOUCHES_TESTS = '1'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:fix1=tests-changed; L1:fix2=tests-changed'
    }

    It 'tests every fourth report the double check rejected' {
        $env:FAKE_VERDICT = 'NOT REAL'
        $env:FAKE_FINDINGS = '5'
        Invoke-Pipeline
        @(Get-Records | Where-Object { $_.stage -eq 'test' } | ForEach-Object { $_.candidate }) -join ',' | Should Be 'L4'
        (Get-Content (Join-Path $out 'report.md') -Raw) | Should Match 'rejected reports tested anyway: 1, of which got a verified test: 1'
    }

    It 'skips finished work when resumed' {
        Invoke-Pipeline
        $calls = @(Get-Calls).Count
        Invoke-Pipeline
        @(Get-Calls).Count | Should Be $calls
        @(Get-Records).Count | Should Be 5
    }

    It 'ends after the current stage when the stop file appears, and resumes from there' {
        $env:FAKE_STOP = Join-Path $out 'stop'
        Invoke-Pipeline
        Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported'
        $env:FAKE_STOP = ''
        Invoke-Pipeline
        @(Get-Records).Count | Should Be 5
    }

    It 'goes on after one candidate fails, and tries it again on resume' {
        $env:FAKE_FINDINGS = '2'
        $env:FAKE_THROW = 'verify1'
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:verify1=error; L2:verify1=REAL; L2:test1=verified'
        @(git -C $repo worktree list).Count | Should Be 1
        (Join-Path $out 'errors.txt') | Should Not Exist
        $env:FAKE_THROW = ''
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:fix1=verified'
        (Get-Content (Join-Path $out 'report.md') -Raw) | Should Not Match 'fake runner broke'
    }

    It 'starts nothing while GPU tests hold their lock, and nothing once the hours are used up' {
        New-Item -ItemType Directory -Path (Join-Path $repo 'dev_tools') -Force | Out-Null
        Set-Content (Join-Path $repo 'dev_tools\.gpu.lock') x
        Invoke-Pipeline @{ Hours = (3 / 3600) }
        Remove-Item (Join-Path $repo 'dev_tools\.gpu.lock')
        Invoke-Pipeline @{ Hours = 0 }
        @(Get-Calls).Count | Should Be 0
    }

    It 'counts a model that fills its context as a result of the model, not as an error to retry' {
        $env:FAKE_FAIL = 'find1'; $env:FAKE_FAIL_SAYS = 'API Error: 500 no user query found in messages.'
        Invoke-Pipeline
        (Get-Stages) | Should Match ':find1=context-full'
    }

    It 'still judges the test a model left behind when its answer ran away' {
        $env:FAKE_FAIL = 'test1'; $env:FAKE_FAIL_SAYS = "API Error: Claude's response exceeded the 128000 output token maximum."
        Invoke-Pipeline
        (Get-Stages) | Should Match 'L1:test1=verified'
        @(Get-Records | Where-Object { $_.stage -eq 'test' })[0].model_error | Should Be 'runaway'
    }

    It 'gives the model the project''s current check script, even at an older base' {
        New-Item -ItemType Directory -Path (Join-Path $repo 'tools') -Force | Out-Null
        Set-Content (Join-Path $repo 'tools\check.ps1') '# old checker'
        git -C $repo add -A
        git -C $repo commit -q -m checker
        Set-Content (Join-Path $repo 'tools\check.ps1') '# today checker'
        Invoke-Pipeline
        @(Get-Content (Join-Path $dir 'checkers.txt') | Where-Object { $_ -ne '# today checker' }).Count | Should Be 0
        @(Get-Content (Join-Path $dir 'checkers.txt')).Count | Should BeGreaterThan 0
    }

    It 'takes the current check script from -CheckScriptSource, and names the check script to the runner with -CheckScript' {
        New-Item -ItemType Directory -Path (Join-Path $repo 'ci') -Force | Out-Null
        Set-Content (Join-Path $repo 'ci\run.ps1') '# old runner'
        git -C $repo add -A
        git -C $repo commit -q -m ci
        Set-Content (Join-Path $dir 'new-run.ps1') '# new runner'
        Invoke-Pipeline @{ CheckScript = 'ci/run.ps1'; CheckScriptSource = (Join-Path $dir 'new-run.ps1') }
        $got = @(Get-Content (Join-Path $dir 'checkscripts.txt') | Where-Object { $_ } | Select-Object -Unique)
        $got -join ',' | Should Be 'ci/run.ps1'
        @(Get-Content (Join-Path $dir 'checkers.txt') | Select-Object -Unique) -join ',' | Should Be '# new runner'
    }

    It 'leaves the runner its own check outside -FindAndTest' {
        Invoke-Pipeline
        @(Get-Content (Join-Path $dir 'skips.txt') | Where-Object { $_ -like '*|True' }).Count | Should Be 0
    }

    It 'has no default repository: -RepoRoot is required' {
        (Get-Command $script).Parameters['RepoRoot'].Attributes.Mandatory -contains $true | Should Be $true
    }

    It 'describes the project to the model with -ProjectDescription, not with a fixed one' {
        Invoke-Pipeline @{ ProjectDescription = 'a tiny compiler' }
        $all = (Get-ChildItem $dir -Filter '*-*.txt' | ForEach-Object { Get-Content $_.FullName -Raw }) -join "`n"
        $all | Should Match 'part of a tiny compiler'
        $all | Should Not Match 'astrophotography'
    }

    It 'names the test project from -TestProjectMap, then -DefaultTestProject, when the file''s own project has no tests' {
        New-Item -ItemType Directory -Path (Join-Path $repo 'src\Lonely'), (Join-Path $repo 'tests\Mapped.Tests') -Force | Out-Null
        Set-Content (Join-Path $repo 'tests\Mapped.Tests\Mapped.Tests.csproj') '<Project />'
        foreach ($i in 1..4) { Add-Content (Join-Path $repo 'src\Lonely\Busy.cs') "// $i"; git -C $repo add -A; git -C $repo commit -q -m "lonely $i" }
        Invoke-Pipeline @{ TestProjectMap = [ordered]@{ '^Lonely$' = 'Mapped.Tests' }; DefaultTestProject = 'Custom.Tests' }
        (@(Get-Calls | Where-Object { $_ -like 'test|*' })[0]) | Should Be 'test||Mapped.Tests|claude'
        Remove-Item $out -Recurse -Force
        Remove-Item (Join-Path $dir 'calls.txt')
        Invoke-Pipeline @{ DefaultTestProject = 'Custom.Tests' }
        (@(Get-Calls | Where-Object { $_ -like 'test|*' })[0]) | Should Be 'test||Custom.Tests|claude'
    }

    It 'waits for the GPU lock file named with -GpuLock' {
        Set-Content (Join-Path $repo 'my.lock') x
        Invoke-Pipeline @{ Hours = (3 / 3600); GpuLock = 'my.lock' }
        @(Get-Calls).Count | Should Be 0
    }
    It 'takes parts not yet checked before the most changed ones' {
        $blob = git -C $repo rev-parse 'HEAD:src/Starcross.Core/Busy.cs'
        New-Item -ItemType Directory -Path $data -Force | Out-Null
        Set-Content (Join-Path $data 'Qwen_Findings_2000-01-01.md') "Checked: src/Starcross.Core/Busy.cs @ $blob"
        Invoke-Pipeline
        @(Get-Records)[0].candidate | Should Be 'src/Starcross.Core/Quiet.cs'
    }

    It 'writes under <DataRoot>\pipeline-runs, outside the repository, when no folder is given' {
        Invoke-Pipeline @{ Out = '' }
        @(Get-ChildItem (Join-Path $data 'pipeline-runs\*\results.jsonl')).Count | Should Be 1
        @(git -C $repo status --porcelain).Count | Should Be 0
    }
    It 'ships a calibration file whose entries are complete (and whose commits exist, when AGENT_LAB_CALIBRATION_REPO names the repository)' {
        $items = Get-Content (Join-Path $PSScriptRoot 'qwen-calibration.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        $items = @($items | ForEach-Object { $_ })
        $verify = @($items | Where-Object { $_.kind -eq 'verify' })
        @($verify | Where-Object { $_.expected -eq 'REAL' }).Count | Should Be 8
        @($verify | Where-Object { $_.expected -eq 'NOT REAL' }).Count | Should Be 8
        @($items | Where-Object { $_.kind -eq 'fix' }).Count | Should Be 5
        @($items | Where-Object { -not ($_.id -and $_.file -and $_.report -and $_.base) }).Count | Should Be 0
        # The commits are the target project's: check them only where that repository is named.
        if ($env:AGENT_LAB_CALIBRATION_REPO) {
            foreach ($item in $items) {
                git -C $env:AGENT_LAB_CALIBRATION_REPO cat-file -e "$($item.base):$($item.file)"
                $LASTEXITCODE | Should Be 0
            }
        }
    }

    It 'requires an explicit harness and forwards it to find and fix stages' {
        $param = (Get-Command $script).Parameters['Harness']
        $param | Should Not BeNullOrEmpty
        $param.Attributes.Mandatory -contains $true | Should Be $true
        Invoke-Pipeline -More @{ Harness = 'gemini' }
        @(Get-Calls) | ForEach-Object { $_ | Should Match '\|gemini$' }
    }

    Context '-FindAndTest' {
        $busy = 'src/Starcross.Core/Busy.cs'
        $quiet = 'src/Starcross.Core/Quiet.cs'

        It 'never runs the verify or fix stages' {
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=verified'
            @(Get-Calls | Where-Object { $_ -like 'verify|*' -or $_ -like 'fix|*' }).Count | Should Be 0
        }

        It 'does not run calibration even when the calibration file has entries' {
            $json = Join-Path $dir 'calibration.json'
            @(@{ id = 'C1'; kind = 'verify'; file = $busy; base = 'HEAD'; report = 'METHOD: One'; expected = 'REAL' }) | ConvertTo-Json | Set-Content $json
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy); Calibration = $json }
            (Get-Stages) | Should Not Match 'C1'
            @(Get-Records | Where-Object { $_.phase -eq 'calibration' }).Count | Should Be 0
            (Get-Content (Join-Path $out 'report.md') -Raw) | Should Not Match 'Practice items'
        }

        It 'tests every finding, and a double check verdict has no effect' {
            $env:FAKE_VERDICT = 'NOT REAL'
            $env:FAKE_FINDINGS = '3'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            @(Get-Records | Where-Object { $_.stage -eq 'test' } | ForEach-Object { $_.candidate }) -join ',' | Should Be 'L1,L2,L3'
        }

        function Add-Lines([string]$Name, [int]$Lines) {
            Set-Content (Join-Path $repo "src\Starcross.Core\$Name") (1..$Lines | ForEach-Object { "// $_" })
            git -C $repo add -A
            git -C $repo commit -q -m $Name
            "src/Starcross.Core/$Name"
        }

        It 'joins a short tail to the part before it' {
            Invoke-Pipeline @{ FindAndTest = $true; Files = @((Add-Lines 'Long.cs' 650)) }
            @(Get-Records | ForEach-Object { $_.candidate }) -join '; ' |
                Should Be 'src/Starcross.Core/Long.cs lines 1-300; src/Starcross.Core/Long.cs lines 301-650'
        }

        It 'reports each failed hunt on a part longer than 300 lines' {
            $env:FAKE_FAIL = 'find1'; $env:FAKE_FAIL_SAYS = 'API Error: 500 no user query found in messages.'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @((Add-Lines 'Long.cs' 340)) }
            (Get-Content (Join-Path $out 'report.md') -Raw) |
                Should Match '## Failed hunts on parts over 300 lines\s+- src/Starcross\.Core/Long\.cs: 340 lines, context-full, peak context \d+'
        }

        It 'lists no failed hunt for a part of 300 lines or fewer, or for a long one that worked' {
            $env:FAKE_FAIL = 'find1'; $env:FAKE_FAIL_SAYS = 'API Error: 500 no user query found in messages.'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @((Add-Lines 'Short.cs' 300), (Add-Lines 'Long.cs' 340)) }
            (Get-Content (Join-Path $out 'report.md') -Raw) | Should Match '## Failed hunts on parts over 300 lines\s+None\.'
        }

        It 'follows the order of -Files, and finds again a part that an earlier run logged' {
            $blob = git -C $repo rev-parse 'HEAD:src/Starcross.Core/Busy.cs'
            New-Item -ItemType Directory -Path $data -Force | Out-Null
            Set-Content (Join-Path $data 'Qwen_Findings_2000-01-01.md') "Checked: src/Starcross.Core/Busy.cs @ $blob"
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($quiet, $busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Quiet.cs:find1=no-bug; src/Starcross.Core/Busy.cs:find1=reported; L1:test1=verified'
        }

        It 'hunts a named file even when nothing has changed it lately' {
            $env:GIT_AUTHOR_DATE = $env:GIT_COMMITTER_DATE = '2000-01-01T00:00:00'
            try {
                Set-Content (Join-Path $repo 'src\Starcross.Core\OldBusy.cs') '// old'
                git -C $repo add -A
                git -C $repo commit -q -m old
            } finally { Remove-Item env:GIT_AUTHOR_DATE, env:GIT_COMMITTER_DATE }
            Invoke-Pipeline @{ FindAndTest = $true; Files = @('src/Starcross.Core/OldBusy.cs') }
            Get-Stages | Should Be 'src/Starcross.Core/OldBusy.cs:find1=reported; L1:test1=verified'
        }

        It 'tries again once after a test that does not build, with the reason' {
            $env:FAKE_CHECK = 'compile'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=build-failed; L1:test2=build-failed'
            (Get-Content (Join-Path $dir 'test-2.txt') -Raw) | Should Match 'build: exit 1'
        }

        It 'does not try again after a test that passes' {
            $env:FAKE_CHECK = 'passes'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=test-passes'
            @(Get-Calls | Where-Object { $_ -like 'test|*' }).Count | Should Be 1
        }

        It 'reports verified tests without fix lines, and unverified reports apart' {
            $env:FAKE_FINDINGS = '2'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            $report = Get-Content (Join-Path $out 'report.md') -Raw
            $ready = [regex]::Match($report, '(?s)## Ready for review.*?(?=\n## )').Value
            $ready | Should Match '- L1: thing 1'
            $ready | Should Match '- L2: thing 2'
            $ready | Should Not Match 'fix:'
            $ready | Should Match 'Floyd:'
            $report | Should Not Match 'fix verified'
            $report | Should Not Match 'calibration'
            $report | Should Match 'Reports without a verified test'
            $report | Should Match 'reports with a verified test: 2 of 2'
        }

        It 'lists a report whose test passes as likely not real' {
            $env:FAKE_CHECK = 'passes'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            $report = Get-Content (Join-Path $out 'report.md') -Raw
            $without = [regex]::Match($report, '(?s)## Reports without a verified test.*?(?=\n## |\z)').Value
            $without | Should Match '- L1: thing 1.*test-passes.*likely not real'
            $report | Should Match 'reports with a verified test: 0 of 1'
        }

        It 'records when the model run ended, when the check began and how long the GPU wait was' {
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            foreach ($r in Get-Records) {
                [datetime]$r.end | Should BeGreaterThan ([datetime]$r.start).AddSeconds(-1)
                $r.gpu_wait_minutes | Should Be 0
            }
            $test = @(Get-Records | Where-Object { $_.stage -eq 'test' })[0]
            [datetime]$test.check_start | Should BeGreaterThan ([datetime]$test.start).AddSeconds(-1)
            [datetime]$test.check_start | Should BeGreaterThan ([datetime]$test.end).AddSeconds(-1)
            @(Get-Records | Where-Object { $_.stage -eq 'find' })[0].check_start | Should BeNullOrEmpty
        }

        It 'counts the time spent waiting for a GPU lock' {
            New-Item -ItemType Directory -Path (Join-Path $repo 'dev_tools') -Force | Out-Null
            $lock = Join-Path $repo 'dev_tools\.gpu.lock'
            Set-Content $lock x
            $job = Start-Job -ScriptBlock { param($l) Start-Sleep -Seconds 4; Remove-Item $l -ErrorAction SilentlyContinue } -ArgumentList $lock
            try { Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) } } finally { Remove-Job $job -Force }
            @(Get-Records)[0].gpu_wait_minutes | Should BeGreaterThan 0
            @(Get-Records | Where-Object { $_.stage -eq 'test' })[0].gpu_wait_minutes | Should Be 0
        }

        It 'ends after the current stage when the stop file appears, and resumes from there' {
            $env:FAKE_STOP = Join-Path $out 'stop'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported'
            $env:FAKE_STOP = ''
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=verified'
        }

        It 'checks a finished test while the next model stage runs, and counts the overlap' {
            $env:FAKE_FINDINGS = '2'
            $env:FAKE_HOLD = 'test:2'
            $env:FAKE_RUN_SECONDS = '2'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Content (Join-Path $dir 'beside.txt') | Should Be 'beside'
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=verified; L2:test1=verified'
            $first = @(Get-Records)[1]
            [datetime]$first.check_end | Should BeGreaterThan ([datetime]$first.check_start)
            $first.overlapped_minutes | Should BeGreaterThan 0
            $first.verify_minutes | Should Not BeLessThan $first.overlapped_minutes
            $first.check_output | Should Exist
            $report = Get-Content (Join-Path $out 'report.md') -Raw
            $sum = (Get-Records | Measure-Object verify_minutes -Sum).Sum
            $report | Should Match ([regex]::Escape(('| Check minutes | {0:0.0} |' -f $sum)))
            $report | Should Match 'reports with a verified test: 2 of 2'
            @(git -C $repo worktree list).Count | Should Be 1
            @(git -C $repo branch --list 'local-agent/*').Count | Should Be 0
        }

        It 'checks beside the next find too, and leaves the worktree of a running check alone' {
            $env:FAKE_HOLD = 'find:2'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy, $quiet) }
            Get-Content (Join-Path $dir 'beside.txt') | Should Be 'beside'
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; src/Starcross.Core/Quiet.cs:find1=no-bug; L1:test1=verified'
            @(git -C $repo worktree list).Count | Should Be 1
            @(git -C $repo branch --list 'local-agent/*').Count | Should Be 0
        }

        It 'never runs two checks at once, and ends only when every check is recorded' {
            $env:FAKE_FINDINGS = '3'
            $env:FAKE_CHECK_SECONDS = '2'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            (Get-Content (Join-Path $dir 'checks.txt')) -join ',' | Should Be 'start 1,end 1,start 2,end 2,start 3,end 3'
            @(Get-Records | Where-Object { $_.stage -eq 'test' -and $_.outcome -eq 'verified' }).Count | Should Be 3
        }

        It 'makes the retry a failed check earns the next model stage' {
            $env:FAKE_FINDINGS = '3'
            $env:FAKE_CHECK = 'compile'
            $env:FAKE_HOLD = 'test:2'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            (Get-Content (Join-Path $dir 'test-2.txt') -Raw) | Should Match 'thing 2'
            $third = Get-Content (Join-Path $dir 'test-3.txt') -Raw
            $third | Should Match 'thing 1'
            $third | Should Match 'An earlier attempt at this was rejected: it does not build'
            @(Get-Records | Where-Object { $_.stage -eq 'test' } | ForEach-Object { "$($_.candidate).$($_.attempt)" } | Sort-Object) -join ',' |
                Should Be 'L1.1,L1.2,L2.1,L2.2,L3.1,L3.2'
        }

        It 'lets checks finish after the stop file, starts no retry, and retries on resume' {
            $env:FAKE_FINDINGS = '2'
            $env:FAKE_CHECK = 'compile'
            $env:FAKE_HOLD = 'test:2'
            $env:FAKE_STOP = Join-Path $out 'stop'
            $env:FAKE_STOP_AT = 'test:2'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=build-failed; L2:test1=build-failed'
            $env:FAKE_STOP = ''; $env:FAKE_HOLD = ''
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            @(Get-Records | Where-Object { $_.stage -eq 'test' } | ForEach-Object { "$($_.candidate).$($_.attempt)" } | Sort-Object) -join ',' |
                Should Be 'L1.1,L1.2,L2.1,L2.2'
            @(Get-Calls | Where-Object { $_ -like 'test|*' }).Count | Should Be 4
        }

        It 'does a test again when the run was killed before its check was recorded' {
            $env:FAKE_HOLD = 'test:9'
            $launch = Join-Path $dir 'launch.ps1'
            Set-Content $launch -Encoding utf8 -Value "& '$script' -Model some:7b -Harness claude -RepoRoot '$repo' -DataRoot '$data' -Runner '$runner' -CheckCommand '$check' -Out '$out' -WaitSeconds 1 -ClaudePath claude -FindAndTest -Files $busy"
            $child = Start-Process powershell -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$launch`"" -WindowStyle Hidden -PassThru
            $until = (Get-Date).AddSeconds(60)
            while (-not (Test-Path (Join-Path $dir 'checks.txt')) -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 200 }
            & taskkill.exe /T /F /PID $child.Id | Out-Null   # only the process tree started above
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported'
            $env:FAKE_HOLD = ''
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=verified'
        }

        It 'resumes a run that the version without overlapping checks recorded' {
            New-Item -ItemType Directory -Path $out -Force | Out-Null
            $head = git -C $repo rev-parse HEAD
            $common = '"phase":"live","attempt":1,"base":"' + $head + '","start":"2026-12-20T19:45:42","end":"2026-12-20T19:52:41","gpu_wait_minutes":0,"minutes":5,"timed_out":false,"repeated_calls":0,"refused_calls":0,"peak_context":1,"tool_calls":1'
            Set-Content (Join-Path $out 'results.jsonl') -Encoding utf8 -Value @(
                '{"candidate":"src/Starcross.Core/Busy.cs","stage":"find","file":"src/Starcross.Core/Busy.cs","verify_minutes":0,"outcome":"reported","findings":["SUMMARY: thing 1","SUMMARY: thing 2"],"ids":["L1","L2"],' + $common + '}'
                '{"candidate":"L1","stage":"test","file":"src/Starcross.Core/Busy.cs","verify_minutes":1.39,"outcome":"build-failed","detail":"it does not build","part":"src/Starcross.Core/Busy.cs","check_start":"2026-12-20T20:03:52",' + $common + '}')
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            @(Get-Calls | Where-Object { $_ -like 'find|*' }).Count | Should Be 0
            @(Get-Records | Select-Object -Skip 2 | ForEach-Object { "$($_.candidate).$($_.attempt)" }) -join ',' | Should Be 'L1.2,L2.1'
        }

        It 'does not count a check that ran beside a model run against -Hours a second time' {
            New-Item -ItemType Directory -Path $out -Force | Out-Null
            Set-Content (Join-Path $out 'results.jsonl') -Encoding utf8 -Value '{"candidate":"L9","phase":"live","stage":"test","attempt":1,"minutes":1,"verify_minutes":600,"overlapped_minutes":600,"gpu_wait_minutes":0,"repeated_calls":0,"refused_calls":0,"peak_context":1,"tool_calls":1,"outcome":"verified","file":"src/Starcross.Core/Busy.cs","base":"0123456789","patch":"x.patch"}'
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($quiet); Hours = 8 }
            @(Get-Calls).Count | Should Be 1
        }

        It 'runs the project''s own check script in the background when no -CheckCommand is given' {
            New-Item -ItemType Directory -Path (Join-Path $repo 'tools') -Force | Out-Null
            Set-Content (Join-Path $repo 'tools\check.ps1') 'param($Only) if (Test-Path tests\Starcross.Core.Tests\NewTests.cs) { "  FAILING N.NewTests.Shows_the_bug: Assert.Equal() Failure $Only"; exit 1 }; exit 0'
            git -C $repo add -A
            git -C $repo commit -q -m checker
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy); CheckCommand = '' }
            Get-Stages | Should Be 'src/Starcross.Core/Busy.cs:find1=reported; L1:test1=verified'
            (Get-Content @(Get-Records)[1].check_output -Raw) | Should Match 'Failure Starcross\.Core\.Tests'
        }

        It 'does not have the runner repeat the check the script makes itself' {
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            @(Get-Content (Join-Path $dir 'skips.txt') | Where-Object { $_ -like 'test|*' }) | Should Be 'test|True'
        }

        It 'starts nothing once the hours are used up, and skips finished work when resumed' {
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy); Hours = 0 }
            @(Get-Calls).Count | Should Be 0
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            $calls = @(Get-Calls).Count
            Invoke-Pipeline @{ FindAndTest = $true; Files = @($busy) }
            @(Get-Calls).Count | Should Be $calls
        }
    }
}
