# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/qwen-bva.Tests.ps1"  (Pester 3)
# Stand-ins take the place of local-agent.ps1 and check.ps1, so no model is loaded and nothing is built.
$script = Join-Path $PSScriptRoot 'qwen-bva.ps1'

$fakeRunner = @'
param($Task, $Model, $Context, $TimeLimitMinutes, $RepoRoot, $Base, $ClaudePath, $Test, $Harness, $CheckScript)
$dir = Split-Path -Parent $PSCommandPath
$stage = if ($Task -match 'Boundary value analysis') { 'write' } elseif ($Task -match 'try to refute') { 'verify' } else { 'fix' }
$name = [guid]::NewGuid().ToString('N')
$wt = Join-Path $dir "wt\$name"
git -C $RepoRoot worktree add -q -b "local-agent/$name" $wt $Base 2>$null
Add-Content (Join-Path $dir 'calls.txt') "$stage|$Test|$env:STARCROSS_NO_GPU"
Add-Content (Join-Path $dir 'harness.txt') "$Harness"
$n = @(Get-Content (Join-Path $dir 'calls.txt') | Where-Object { $_ -like "$stage|*" }).Count
[IO.File]::WriteAllText((Join-Path $dir "$stage-$n.txt"), $Task)
$answer = 'done'
if ($stage -eq 'write') {
    $file = [regex]::Match($Task, 'tests/[\w./]+/Bva\w+Tests\.cs').Value
    $class = [IO.Path]::GetFileNameWithoutExtension($file)
    $gpu = if ($env:FAKE_GPU) { '    // ComputeSharp' } else { '' }
    $rows = if ($env:FAKE_ALL_PASS) { '    [InlineData(0, 0)] // doc: at zero', '    [InlineData(1, 1)] // doc: above zero' }
    else { '    [InlineData(-1, 0)] // doc: below zero gives zero', '    [InlineData(0, 0)] // doc: at zero',
        '    [InlineData(1, 1)] // doc: above zero', '    [InlineData(-7, 7)]' }
    Set-Content (Join-Path $wt $file) (@("public class $class", '{', '    [Theory]') + $rows + @($gpu,
        '    public void Floor_at_the_boundary(int value, int expected)', '    {',
        '        Assert.Equal(expected, Limits.Floor(value));', '    }', '}'))
    if ($env:FAKE_EDITS_EXISTING) { Add-Content (Join-Path $wt 'tests\Starcross.Core.Tests\NamesTests.cs') '// edited' }
    $answer = "done`nQUESTION: int.MinValue - should it clamp?"
}
if ($stage -eq 'verify') {
    $verdict = if ($env:FAKE_VERDICT) { $env:FAKE_VERDICT } else { 'REAL' }
    $answer = "VERDICT: $verdict`nREASON: because`nCALLER: src/x.cs Y"
}
if ($stage -eq 'fix') {
    Add-Content (Join-Path $wt 'src\Starcross.Core\Limits.cs') '// fixed'
    if ($env:FAKE_FIX_TOUCHES_TESTS) { Add-Content (Join-Path $wt 'tests\Starcross.Core.Tests\NamesTests.cs') '// weakened' }
}
$log = Join-Path $dir "$name.jsonl"
Set-Content $log '{"type":"result","num_turns":3,"usage":{"input_tokens":1000,"output_tokens":25}}'
[pscustomobject]@{ Result = $answer; Failed = $false; TimedOut = $false; Refused = 0; Minutes = 1.5
    Branch = "local-agent/$name"; Worktree = $wt; Log = $log }
'@

# A row fails when its first value is negative, until src says it is fixed.
$fakeCheck = @'
param($Worktree, $Project)
$dir = Split-Path -Parent $PSCommandPath
Add-Content (Join-Path $dir 'limits.txt') "$env:STARCROSS_TEST_HANG_TIMEOUT"
$fixed = (Get-Content (Join-Path $Worktree 'src\Starcross.Core\Limits.cs') -Raw) -match '// fixed'
$added = @(Get-ChildItem (Join-Path $Worktree "tests\$Project") -Filter 'Bva*.cs')
if ($added -and $env:FAKE_CHECK -eq 'compile') { 'build: exit 1  (log x)'; '    error CS0103: nope'; exit 1 }
'build: exit 0  (log x)'
$bad = 0
foreach ($file in $added) {
    Copy-Item $file.FullName (Join-Path $dir 'ran.cs') -Force
    foreach ($line in Get-Content $file.FullName) {
        if ($line -notmatch 'InlineData\((-\d+), (\d+), (\d+)\)' -or $fixed) { continue }
        $message = if ($env:FAKE_CHECK -eq 'throws') { 'System.InvalidOperationException : boom' } else { 'Assert.Equal() Failure: Values differ' }
        "  FAILING Starcross.Core.Tests.$($file.BaseName).Floor_at_the_boundary(value: $($Matches[1]), expected: $($Matches[2]), bvaRow: $($Matches[3])): $message"
        $bad++
    }
}
if ($bad) { 'tests: exit 1  (log x)'; exit 1 }
'check: ok'
exit 0
'@

Describe 'qwen-bva' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("qwen-bva-test-" + [guid]::NewGuid())
        $repo = Join-Path $dir 'repo'
        function Save-File([string]$Path, [string[]]$Lines) {
            $full = Join-Path $repo $Path
            New-Item -ItemType Directory -Path (Split-Path -Parent $full) -Force | Out-Null
            Set-Content $full $Lines
        }
        function New-TestFile([string]$Path, [string]$Type, [string[]]$Names, [string]$ClassTrait) {
            $lines = @('namespace X;', '')
            if ($ClassTrait) { $lines += "[Trait(`"Category`", `"$ClassTrait`")]" }
            $lines += "public class $([IO.Path]::GetFileNameWithoutExtension($Path))", '{'
            foreach ($name in $Names) {
                $trait = if ($name -match '^(Slow|Flaky|Gpu)_') { "    [Trait(`"Category`", `"$($Matches[1])`")]" }
                if ($trait) { $lines += $trait }
                $lines += '    [Fact]', "    public void $name()", '    {', "        $Type.Floor(1);", '    }', ''
            }
            Save-File $Path ($lines + '}')
        }
        New-Item -ItemType Directory -Path $repo -Force | Out-Null
        git -C $repo init -q
        git -C $repo checkout -q -b main
        git -C $repo config core.autocrlf false
        git -C $repo config user.name t
        git -C $repo config user.email t@t
        Save-File '.gitignore' 'dev_tools/'
        Save-File 'src\Starcross.Core\Limits.cs' 'public static class Limits', '{',
            '    /// <summary>Never below zero.</summary>', '    public static int Floor(int value) => value < 0 ? 0 : value;', '}'
        Save-File 'src\Starcross.Core\Names.cs' 'public static class Names', '{', '    public static string Floor(string s) => s;', '}'
        foreach ($p in 'Core', 'App', 'Compute.Gpu') { Save-File "tests\Starcross.$p.Tests\Starcross.$p.Tests.csproj" '<Project />' }
        New-TestFile 'tests\Starcross.Core.Tests\NamesTests.cs' Names 'Keeps_a_name'
        New-TestFile 'tests\Starcross.Core.Tests\LimitsTests.cs' Limits 'One', 'Two', 'Three', 'Four', 'Slow_one', 'Flaky_one', 'Gpu_one'
        New-TestFile 'tests\Starcross.Core.Tests\SlowClassTests.cs' Limits 'In_a_slow_class' 'Slow'
        New-TestFile 'tests\Starcross.App.Tests\LimitsTests.cs' Limits 'In_the_app'
        New-TestFile 'tests\Starcross.Compute.Gpu.Tests\LimitsTests.cs' Limits 'On_the_card'
        git -C $repo add -A
        git -C $repo commit -q -m start
        $runner = Join-Path $dir 'fake-runner.ps1'
        $check = Join-Path $dir 'fake-check.ps1'
        Set-Content $runner $fakeRunner -Encoding utf8
        Set-Content $check $fakeCheck -Encoding utf8
        $out = Join-Path $dir 'out'
        function Invoke-Bva([hashtable]$More = @{}) {
            $all = @{ Model = 'some:7b'; Harness = 'claude'; RepoRoot = $repo; DataRoot = (Join-Path $dir 'data'); Runner = $runner; CheckCommand = $check; Out = $out
                WaitSeconds = 1; Count = 1; ClaudePath = 'claude'
                ExcludeSource = 'src/Starcross.App/*', 'src/Starcross.Compute.Gpu/*'; ExcludeTestProject = 'Starcross.App.Tests'
                ChildEnvironment = @{ STARCROSS_NO_GPU = '1'; STARCROSS_TEST_HANG_TIMEOUT = '2m' } }
            foreach ($key in $More.Keys) { if ($null -eq $More[$key]) { $all.Remove($key) } else { $all[$key] = $More[$key] } }
            & $script @all | Out-Null
        }
        function Get-Records {
            $file = Join-Path $out 'results.jsonl'
            if (Test-Path $file) { @(Get-Content $file -Encoding UTF8 | ForEach-Object { $_ | ConvertFrom-Json }) } else { @() }
        }
        function Get-Stages { @(Get-Records | ForEach-Object { "$($_.candidate):$($_.stage)$($_.attempt)=$($_.outcome)" }) -join '; ' }
        function Get-Calls { $f = Join-Path $dir 'calls.txt'; if (Test-Path $f) { @(Get-Content $f) } else { @() } }
        function Get-Seeds { @((Get-Content (Join-Path $out 'seeds.json') -Raw | ConvertFrom-Json) | ForEach-Object { $_ }) }
        function Get-Report { Get-Content (Join-Path $out 'report.md') -Raw }
    }
    AfterEach {
        Get-ChildItem env:FAKE_* | ForEach-Object { Remove-Item "env:$($_.Name)" }
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'picks only fast tests, at most 3 from one file, boundary code first' {
        Invoke-Bva @{ Count = 100; SelectOnly = $true }
        $seeds = Get-Seeds
        ($seeds | ForEach-Object { $_.method }) -join ',' | Should Be 'One,Two,Three,Keeps_a_name'
        $seeds[0].source | Should Be 'src/Starcross.Core/Limits.cs'
        $seeds[0].file | Should Be 'tests/Starcross.Core.Tests/LimitsTests.cs'
        @(Get-Calls).Count | Should Be 0
    }

    It 'prefers a number that goes into the code to file work, and is not misled by a nested class' {
        Save-File 'src\Starcross.Core\Store.cs' 'public static class Store', '{',
            '    public static void Save(int a) { if (a < 0 || a > 9 || a == 5 || a >= 7 || a <= 2) File.WriteAllText("x", "y"); }', '}'
        Save-File 'tests\Starcross.Core.Tests\StoreTests.cs' 'public class StoreTests', '{', '    private class Helper', '    {', '    }', '',
            '    [Fact]', '    public async Task Saves()', '    {', '        Store.Save(1);', '    }', '}'
        git -C $repo add -A
        git -C $repo commit -q -m store
        Invoke-Bva @{ Count = 100; SelectOnly = $true }
        $seeds = Get-Seeds
        $seeds[0].method | Should Be 'One'
        ($seeds | Where-Object { $_.method -eq 'Saves' }).class | Should Be 'StoreTests'
    }

    It 'keeps only the failing rows, double checks and fixes them' {
        Invoke-Bva
        Get-Stages | Should Be 'S1:test1=verified; S1:verify1=REAL; S1:fix1=verified'
        $records = Get-Records
        $records[0].rows_written | Should Be 4
        $records[0].rows_failed | Should Be 1
        $patch = Get-Content $records[0].patch -Raw
        $patch | Should Match '\+\s*\[InlineData\(-1, 0\)\] // doc'
        $patch | Should Not Match 'InlineData\(0, 0\)|InlineData\(-7|bvaRow|pragma'
        (Get-Content $records[2].patch -Raw) | Should Match '\+// fixed'
        (Get-Content (Join-Path $dir 'ran.cs') -Raw) | Should Not Match 'InlineData\(-7'
        $report = Get-Report
        $report | Should Match '(?m)^Status: finished\. Time used \d+\.\d of 12 h'
        $report | Should Match '\| S1 LimitsTests\.One \| \d+\.\d \| 4 \| 1 \| REAL \| verified \|'
        $report | Should Match "(?s)## Ready for review.*S1-test-1\.patch.*S1-fix-1\.patch"
        $report | Should Match '(?s)## Questions with no source.*S1: int\.MinValue - should it clamp\?'
    }

    It 'asks for no commands while writing, keeps the GPU shut, and leaves no worktrees' {
        Invoke-Bva
        (Get-Calls)[0] | Should Be 'write||1'
        (Get-Calls)[2] | Should Be 'fix|Starcross.Core.Tests|1'
        (Get-Content (Join-Path $dir 'verify-1.txt') -Raw) | Should Match '(?s)\.NET.*verify|verify.*\.NET'
        @(git -C $repo branch --list 'local-agent/*').Count | Should Be 0
        @(git -C $repo worktree list).Count | Should Be 1
        @(git -C $repo status --porcelain).Count | Should Be 0
    }

    It 'gives every check a hang limit, so that one row cannot stall the run' {
        Invoke-Bva
        @(Get-Content (Join-Path $dir 'limits.txt') | Where-Object { $_ -ne '2m' }).Count | Should Be 0
        @(Get-Content (Join-Path $dir 'limits.txt')).Count | Should Not Be 0
        $env:STARCROSS_TEST_HANG_TIMEOUT | Should BeNullOrEmpty
    }

    It 'hands the named harness to every run, and has no default for it' {
        Invoke-Bva
        @(Get-Content (Join-Path $dir 'harness.txt')) -join ',' | Should Be 'claude,claude,claude'
        $parameter = (Get-Command $script).Parameters['Harness']
        @($parameter.Attributes | Where-Object { $_.Mandatory }).Count | Should Be 1
    }

    It 'keeps the writing task small: one input, few rows, few files, the file written early' {
        Invoke-Bva
        $prompt = Get-Content (Join-Path $dir 'write-1.txt') -Raw
        $prompt | Should Match 'only the input the seed test is about'
        $prompt | Should Match 'at most 8 rows'
        $prompt | Should Match 'at most 6 files'
        $prompt | Should Match 'offset and limit'
        $prompt | Should Match 'Do not read \.specify or tests/README\.md'
        $prompt | Should Not Match 'For each input of the code'
    }

    It 'drops the file when every row passes' {
        $env:FAKE_ALL_PASS = '1'
        Invoke-Bva
        Get-Stages | Should Be 'S1:test1=all-pass'
        @(Get-ChildItem (Join-Path $out 'patches')).Count | Should Be 0
        Get-Report | Should Match '\| S1 LimitsTests\.One \| \d+\.\d \| 2 \| 0 \| all-pass \| - \|'
    }

    It 'counts an unhandled exception at a boundary as a failure' {
        $env:FAKE_CHECK = 'throws'
        Invoke-Bva
        (Get-Stages) | Should Match '^S1:test1=verified; S1:verify1=REAL'
    }

    It 'retries a build error once, with the errors' {
        $env:FAKE_CHECK = 'compile'
        Invoke-Bva
        Get-Stages | Should Be 'S1:test1=build-failed; S1:test2=build-failed'
        (Get-Content (Join-Path $dir 'write-2.txt') -Raw) | Should Match 'error CS0103'
    }

    It 'does not fix what the double check calls NOT REAL' {
        $env:FAKE_VERDICT = 'NOT REAL'
        Invoke-Bva
        Get-Stages | Should Be 'S1:test1=verified; S1:verify1=NOT REAL'
    }

    It 'rejects a fix that changes test files, and retries once' {
        $env:FAKE_FIX_TOUCHES_TESTS = '1'
        Invoke-Bva
        (Get-Stages) | Should Match 'S1:fix1=tests-changed; S1:fix2=tests-changed'
        Get-Report | Should Match '\| REAL \| tests-changed \|'
    }

    It 'does not run a new test that changes existing files or names the GPU' {
        $env:FAKE_EDITS_EXISTING = '1'
        Invoke-Bva
        Get-Stages | Should Be 'S1:test1=not-a-new-file'
        $env:FAKE_EDITS_EXISTING = ''
        $env:FAKE_GPU = '1'
        Invoke-Bva @{ Count = 2 }
        (Get-Stages) | Should Match 'S2:test1=gpu-test$'
        (Join-Path $dir 'ran.cs') | Should Not Exist
    }

    It 'goes on with new seeds when run again with a larger count' {
        $env:FAKE_ALL_PASS = '1'
        Invoke-Bva @{ Count = 2 }
        $first = (Get-Seeds | ForEach-Object { $_.method }) -join ','
        Invoke-Bva @{ Count = 100 }
        @(Get-Calls).Count | Should Be 4
        ((Get-Seeds)[0..1] | ForEach-Object { $_.method }) -join ',' | Should Be $first
        @(Get-Records | ForEach-Object { $_.candidate }) -join ',' | Should Be 'S1,S2,S3,S4'
    }

    It 'starts nothing once the hours are used up' {
        Invoke-Bva @{ Hours = 0 }
        @(Get-Calls).Count | Should Be 0
    }

    It 'has no default repository: -RepoRoot is required' {
        (Get-Command $script).Parameters['RepoRoot'].Attributes.Mandatory -contains $true | Should Be $true
    }

    It 'takes every project''s tests when nothing is excluded' {
        Invoke-Bva @{ Count = 100; SelectOnly = $true; ExcludeSource = @(); ExcludeTestProject = @() }
        (Get-Seeds | ForEach-Object { $_.method }) -join ',' | Should Match 'In_the_app'
    }

    It 'keeps the seeds, report and records under <DataRoot>\bva-runs when no folder is given' {
        Invoke-Bva @{ Out = ''; SelectOnly = $true; Count = 100 }
        @(Get-ChildItem (Join-Path $dir 'data\bva-runs\*\seeds.json')).Count | Should Be 1
    }

    It 'sets only the child environment it is given, and puts it back afterwards' {
        Invoke-Bva @{ ChildEnvironment = @{ LAB_TEST_VAR = 'on' } }
        (Get-Calls)[0] | Should Be 'write||'
        $env:LAB_TEST_VAR | Should BeNullOrEmpty
    }

    It 'takes what the caller leaves out from <DataRoot>\lab-project.psd1, so the GPU stays shut' {
        New-Item -ItemType Directory -Path (Join-Path $dir 'data') -Force | Out-Null
        Set-Content (Join-Path $dir 'data\lab-project.psd1') "@{ ChildEnvironment = @{ STARCROSS_NO_GPU = '1'; STARCROSS_TEST_HANG_TIMEOUT = '2m' } }"
        Invoke-Bva @{ ChildEnvironment = $null }
        (Get-Calls)[0] | Should Be 'write||1'
        @(Get-Content (Join-Path $dir 'limits.txt') | Where-Object { $_ -ne '2m' }).Count | Should Be 0
        $env:STARCROSS_NO_GPU | Should BeNullOrEmpty
    }

    It 'lets an argument the caller passes win over <DataRoot>\lab-project.psd1' {
        New-Item -ItemType Directory -Path (Join-Path $dir 'data') -Force | Out-Null
        Set-Content (Join-Path $dir 'data\lab-project.psd1') "@{ ChildEnvironment = @{ STARCROSS_NO_GPU = '1' } }"
        Invoke-Bva @{ ChildEnvironment = @{ LAB_TEST_VAR = 'on' } }
        (Get-Calls)[0] | Should Be 'write||'
    }

    It 'keeps the GPU shut and a hung row short on Starcross: data\starcross\lab-project.psd1 says so' {
        . (Join-Path $PSScriptRoot 'lab-paths.ps1')
        $settings = Get-LabProjectSettings -DataRoot (Join-Path (Split-Path -Parent $PSScriptRoot) 'data\starcross')
        $settings.ChildEnvironment.STARCROSS_NO_GPU | Should Be '1'
        $settings.ChildEnvironment.STARCROSS_TEST_HANG_TIMEOUT | Should Be '2m'
    }

    It 'describes the project to the model with -ProjectDescription' {
        Invoke-Bva @{ ProjectDescription = 'a tiny compiler' }
        $all = (Get-ChildItem $dir -Filter '*-*.txt' | ForEach-Object { Get-Content $_.FullName -Raw }) -join "`n"
        $all | Should Match 'one test of a tiny compiler'
        $all | Should Match 'part of a tiny compiler'
        $all | Should Not Match 'astrophotography'
    }
}
