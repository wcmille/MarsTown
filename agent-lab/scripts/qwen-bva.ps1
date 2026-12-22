<#
.SYNOPSIS
  Boundary value analysis by a local model: from a fast seed test, one [Theory] of the boundary rows nobody tests.
.DESCRIPTION
  qwen-bva.ps1 -RepoRoot <project repository> -Harness <claude|gemini> [-DataRoot <folder>] [-Count 100] [-Out <folder>] [-Hours 12] [-SelectOnly]
  The script, without a model, picks -Count fast tests (no GPU project, no App.Tests, no Slow, Flaky or GPU test, at
  most 3 from one file) and keeps the list in <Out>\seeds.json. Each seed is one batch: a local-agent.ps1 run writes one
  [Theory] in a new test file; the script builds and runs it and keeps only the failing rows; a fresh run double-checks
  them; if REAL, another fixes the bug. Records, patches, stop file, resume and the GPU-lock wait are those of
  qwen-pipeline.ps1, whose functions this script reads from it. Results are in <Out>\report.md. Nothing is committed to
  any branch. A later run with a larger -Count and the same -Out goes on with new seeds.
  -Out defaults to <DataRoot>\bva-runs\<time>; -DataRoot defaults to <agent-lab>\data\<leaf name of -RepoRoot, lower case>.
  Expects of the project what qwen-pipeline.ps1 does (a C# and xUnit layout: src/*.cs, tests/<Project>.Tests, a check script that
  takes -Only; -CheckScript, -CheckScriptSource, -CheckCommand, -GpuLock, -HidePaths are those of qwen-pipeline.ps1), and that
  its tests are in tests/*/*.cs with [Fact] and [Theory]. -ExcludeSource (like patterns on src paths) and -ExcludeTestProject
  (like patterns on test project names) keep seeds out, for example GPU or UI projects. -ChildEnvironment (name = value) is set
  for the run and restored afterwards, for example variables that keep the GPU shut or end a hung test.
  Any parameter left out is taken from <DataRoot>\lab-project.psd1 when that file names it (Starcross's sets -ChildEnvironment,
  so a run on Starcross keeps the GPU shut even when the caller forgets it); an argument given always wins.
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('claude', 'gemini')][string]$Harness,
    [int]$Count = 100,
    [string]$Model = 'qwen3.8:27b',
    [string]$Out,
    [double]$Hours = 12,
    [int]$Context = 131072,
    [double]$TimeLimitMinutes = 15,
    [string]$Since = '8 weeks ago',
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string]$DataRoot,
    [string]$Runner,
    [string]$CheckCommand,
    [string]$CheckScript = 'tools/check.ps1',
    [string]$CheckScriptSource,
    [string]$GpuLock = 'dev_tools\.gpu.lock',
    [string]$ProjectDescription = 'a software program',
    [string[]]$HidePaths = @('docs/Qwen_*', 'docs/Orchestration_*', 'docs/*_Notes_*', 'tools/qwen-calibration.json'),
    [string[]]$ExcludeSource = @(),
    [string[]]$ExcludeTestProject = @(),
    [System.Collections.IDictionary]$ChildEnvironment = @{},
    [string]$ClaudePath = '',
    [int]$WaitSeconds = 60,
    [switch]$SelectOnly
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'lab-paths.ps1')
$DataRoot = Resolve-DataRoot -RepoRoot $RepoRoot -DataRoot $DataRoot -LabRoot (Split-Path -Parent $PSScriptRoot)
$fromSettings = @(Set-LabProjectDefaults -Settings (Get-LabProjectSettings -DataRoot $DataRoot) -BoundParameters $PSBoundParameters -Parameters $MyInvocation.MyCommand.Parameters)
if ($fromSettings.Count) { Write-Host "qwen-bva: from $DataRoot\lab-project.psd1: $($fromSettings -join ', ')" }
if (-not $CheckScriptSource) { $CheckScriptSource = Join-Path $RepoRoot ($CheckScript -replace '/', '\') }
if (-not $Runner) { $Runner = Join-Path $PSScriptRoot 'local-agent.ps1' }
if (-not $Out) { $Out = Join-Path $DataRoot "bva-runs\$(Get-Date -Format 'yyyyMMdd-HHmmss')" }
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
$toolsRoot = $PSScriptRoot
# Used by those functions.
$checkRun = Join-Path $PSScriptRoot 'qwen-pipeline-check.ps1'
$modelRuns = New-Object Collections.Generic.List[object]
$utf8 = New-Object Text.UTF8Encoding $false
$clock = [Diagnostics.Stopwatch]::StartNew()

# The stage machinery is qwen-pipeline.ps1's own: its functions are read from that file, so there is one copy.
$shared = 'Invoke-Git', 'Get-SpentMinutes', 'Test-Continue', 'Test-GpuBusy', 'Wait-Gpu', 'New-TempCommit', 'Remove-Runs',
    'Measure-Log', 'ConvertTo-Check', 'Invoke-Check', 'Get-Baseline', 'Test-Fix', 'Set-Verdict', 'Save-Record', 'Invoke-Stage', 'Get-Feedback'
$ast = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'qwen-pipeline.ps1'), [ref]$null, [ref]$null)
$found = @($ast.FindAll({ $args[0] -is [Management.Automation.Language.FunctionDefinitionAst] }, $false) |
        Where-Object { $shared -contains $_.Name })
if ($found.Count -ne $shared.Count) { throw 'qwen-bva: qwen-pipeline.ps1 no longer has all the functions used here.' }
foreach ($function in $found) {
    . ([scriptblock]::Create($function.Extent.Text.Replace('$PSScriptRoot', '$toolsRoot').Replace('qwen-pipeline', 'qwen-bva')))
}

foreach ($folder in '', 'patches', 'answers', 'logs', 'work') {
    New-Item -ItemType Directory -Path (Join-Path $Out $folder) -Force | Out-Null
}
$results = Join-Path $Out 'results.jsonl'
$seedFile = Join-Path $Out 'seeds.json'
$stopFile = Join-Path $Out 'stop'
Remove-Item $stopFile -ErrorAction SilentlyContinue

# --- Selection -----------------------------------------------------------------------------------------------------

# Only these values of the Category trait run in the default run and need no device of their own.
$safeCategories = 'Enumeration', 'NoDevice', 'Safety'
function Test-SlowAttributes([string]$Text) {
    if ($Text -match '\b(RealFramesFact|TimingFact|ExperimentFact)\b') { return $true }
    foreach ($m in [regex]::Matches($Text, 'Trait\(\s*"Category"\s*,\s*([^)]+)\)')) {
        if ($safeCategories -notcontains $m.Groups[1].Value.Trim().Trim('"')) { return $true }
    }
    $false
}

# Each [Fact] or [Theory] of one file that the default run takes: class, method, line number and body.
function Get-FastTests([string[]]$Lines) {
    $attributes = ''; $class = ''; $classBad = $false; $open = 0
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        $line = $Lines[$i].Trim()
        if ($open -gt 0 -or $line.StartsWith('[')) {
            $attributes += " $line"
            $open += ($line -replace '"(\\.|[^"\\])*"', '' -replace '[^\[]', '').Length - ($line -replace '"(\\.|[^"\\])*"', '' -replace '[^\]]', '').Length
            continue
        }
        if (-not $line -or $line.StartsWith('//')) { continue }
        if ($line -match '^[\w\s]*\bclass\s+(\w+)') {
            # A nested helper class does not take the tests that follow it: only an outer class names them.
            $name = $Matches[1]
            if ($Lines[$i] -match '^\S') {
                $class = $name
                $classBad = Test-SlowAttributes $attributes
            }
        } elseif (-not $classBad -and $attributes -match '\[\s*(Fact|Theory)\b' -and -not (Test-SlowAttributes $attributes) -and
            $line -match '^public\s+(?:async\s+)?(?:static\s+)?[\w<>\[\]?]+\s+(\w+)\s*[(<]') {
            $method = $Matches[1]
            $indent = $Lines[$i].Length - $Lines[$i].TrimStart().Length
            $next = [regex]"^\s{$indent}(\[|public\b|private\b|\})"
            $end = $i + 1
            while ($end -lt $Lines.Count -and -not ($end -gt $i + 1 -and $next.IsMatch($Lines[$end]))) { $end++ }
            [pscustomobject]@{ Class = $class; Method = $method; Line = $i + 1; Body = ($Lines[$i..($end - 1)] -join "`n") }
        }
        $attributes = ''
    }
}

$boundaryPattern = [regex]'\b(int|long|uint|ushort|byte|float|double)\??\s+\w+\s*[,)]|[<>]=?\s*-?\d|[=!]=\s*-?\d|Math\.(Min|Max|Clamp|Abs|Floor|Ceiling)|\.(Count|Length)\b|ThrowIf|ArgumentOutOfRange|IsNullOrEmpty'

# Code that lives on files, databases or threads has few boundaries to vary, and its tests are seldom quick.
$slowPattern = [regex]'\b(File|Directory)\.|FileStream|Sqlite|SemaphoreSlim|Channel<|\basync\b|\bawait\b|Temp(orary)?(Folder|Directory|Path)'

function Get-Candidates {
    $churn = @{}
    Invoke-Git -C $RepoRoot log "--since=$Since" --format= --name-only HEAD '--' 'src/*.cs' |
        Where-Object { $_ } | ForEach-Object { $churn[$_] = 1 + $churn[$_] }
    $sources = @{}
    foreach ($path in @(Invoke-Git -C $RepoRoot ls-files 'src/*.cs')) {
        if (@($ExcludeSource | Where-Object { $path -like $_ }).Count) { continue }
        $type = ($path -split '/')[-1] -replace '\..*$', ''
        if (-not $sources.ContainsKey($type)) { $sources[$type] = New-Object Collections.ArrayList }
        [void]$sources[$type].Add($path)
    }
    $texts = @{}; $scores = @{}
    foreach ($file in @(Invoke-Git -C $RepoRoot ls-files 'tests/*.cs')) {
        $project = ($file -split '/')[1]
        if ($project -notlike '*.Tests' -or $ExcludeTestProject -contains $project -or $project -match 'Gpu') { continue }
        $path = Join-Path $RepoRoot $file
        if (-not (Test-Path $path)) { continue }
        $lines = [IO.File]::ReadAllLines($path)
        $subject = ($file -split '/')[-1] -replace 'Tests?\.cs$', ''
        $area = 'src/' + ($project -replace '\.Tests$', '') + '/'
        foreach ($test in @(Get-FastTests $lines)) {
            $types = @([regex]::Matches($test.Body, '\b[A-Z]\w+\b') | ForEach-Object { $_.Value }) + $subject |
                Select-Object -Unique | Where-Object { $sources.ContainsKey($_) }
            $calls = @([regex]::Matches($test.Body, '\.([A-Z]\w+)\s*[(<]') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
            $best = $null; $bestScore = -1.0
            foreach ($type in $types) {
                foreach ($source in $sources[$type]) {
                    if (-not $texts.ContainsKey($source)) { $texts[$source] = [IO.File]::ReadAllText((Join-Path $RepoRoot $source)) }
                    if (-not $scores.ContainsKey($source)) { $scores[$source] = [Math]::Min($boundaryPattern.Matches($texts[$source]).Count, 30) }
                    if (-not $scores[$source]) { $score = 0.0 }
                    else {
                        # The members the test calls count for far more than the rest of the file.
                        $hits = 0
                        foreach ($call in $calls) {
                            $key = "$source|$call"
                            if (-not $scores.ContainsKey($key)) {
                                $m = [regex]::Match($texts[$source], "(?m)^\s*(public|internal)\b[^=\r\n]*\b$call\s*(<[^>\r\n]*>)?\(")
                                $scores[$key] = if ($m.Success) {
                                    $member = $texts[$source].Substring($m.Index, [Math]::Min(800, $texts[$source].Length - $m.Index))
                                    10 * [Math]::Min($boundaryPattern.Matches($member).Count, 6)
                                } else { 0 }
                            }
                            $hits = [Math]::Max($hits, $scores[$key])
                        }
                        # Numbers written in the test are inputs to vary.
                        $numbers = [regex]::Matches($test.Body, '(?<![\w."])-?\d+(\.\d+)?').Count
                        $score = ($hits + $scores[$source] / 5) * (1 + [Math]::Sqrt([int]$churn[$source])) * (1 + [Math]::Min($numbers, 10) / 5)
                        if ($slowPattern.IsMatch($texts[$source])) { $score *= 0.3 }
                        if ($slowPattern.IsMatch($test.Body)) { $score *= 0.2 }
                        if ($type -eq $subject) { $score *= 2 }
                        if ($source.StartsWith($area)) { $score *= 1.5 }
                    }
                    if ($score -gt $bestScore) { $best = $source; $bestScore = $score }
                }
            }
            if ($best) {
                [pscustomobject]@{ project = $project; file = $file; class = $test.Class; method = $test.Method
                    line = $test.Line; source = $best; score = [Math]::Round($bestScore, 1); round = 0 }
            }
        }
    }
}

# The list in seeds.json, made longer if -Count asks for more. Seeds already listed never change.
function Get-Seeds {
    $seeds = @()
    if (Test-Path $seedFile) { $seeds = @(Get-Content $seedFile -Raw -Encoding UTF8 | ConvertFrom-Json | ForEach-Object { $_ }) }
    if ($seeds.Count -ge $Count) { return $seeds }
    $taken = @{}; $perFile = @{}; $perSource = @{}
    foreach ($seed in $seeds) {
        $taken["$($seed.file)|$($seed.class)|$($seed.method)"] = $true
        $perFile[$seed.file] = 1 + $perFile[$seed.file]
        $perSource[$seed.source] = 1 + $perSource[$seed.source]
    }
    $candidates = @(Get-Candidates | Where-Object { -not $taken.ContainsKey("$($_.file)|$($_.class)|$($_.method)") } |
            Sort-Object @{ Expression = 'score'; Descending = $true }, file, line)
    # One test for each piece of code before a second for any; code with no boundary to be seen comes last.
    foreach ($c in $candidates) {
        $c.round = if ($c.score -gt 0) { [int]$perSource[$c.source] } else { 1000000 }
        $perSource[$c.source] = 1 + $perSource[$c.source]
    }
    foreach ($c in @($candidates | Sort-Object round, @{ Expression = 'score'; Descending = $true }, file, line)) {
        if ($seeds.Count -ge $Count) { break }
        if ($perFile[$c.file] -ge 3) { continue }
        $perFile[$c.file] = 1 + $perFile[$c.file]
        $seeds += [pscustomobject]@{ id = "S$($seeds.Count + 1)"; project = $c.project; file = $c.file; class = $c.class
            method = $c.method; line = $c.line; source = $c.source; score = $c.score }
    }
    [IO.File]::WriteAllText($seedFile, (ConvertTo-Json -InputObject @($seeds)), $utf8)
    $seeds
}

# --- The write stage's verdict -------------------------------------------------------------------------------------

# Invoke-Stage calls this for its 'test' stage. Builds and runs the new theory once and keeps only the failing rows.
function Test-NewTest([string]$Worktree, [string]$SanBase, [string]$Project, [string[]]$Changed, [string]$Patch) {
    if (-not $Changed) { return @{ outcome = 'no-change'; detail = 'no uncovered variant was written' } }
    $project = $Item.extra.project
    $status = @(Invoke-Git -C $Worktree diff --cached --name-status --no-renames $SanBase)
    if ($status.Count -ne 1 -or $status[0] -notmatch "^A\ttests/$([regex]::Escape($project))/.+\.cs$") {
        return @{ outcome = 'not-a-new-file'; detail = "it must add one new .cs file under tests/$project/ and change nothing else: $($status -join ', ')" }
    }
    $path = Join-Path $Worktree $Changed[0]
    $bytes = [IO.File]::ReadAllBytes($path)
    $encoding = New-Object Text.UTF8Encoding ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
    $text = [IO.File]::ReadAllText($path)
    # The developer's permission is needed for GPU code, and a slow test is not wanted, so such a file is not run.
    if ($text -match '(?i)gpu|ComputeSharp|GraphicsDevice|Cuda|OpenCL') { return @{ outcome = 'gpu-test'; detail = 'the new file names the GPU; not run' } }
    if (Test-SlowAttributes $text) { return @{ outcome = 'slow-test'; detail = 'the new file has a slow or special category; not run' } }

    $lines = $text -split "`n"
    $rowPattern = '^(?<start>\s*\[InlineData\(.*)(?<end>\)\]\s*(?<source>//\s*\S.*)?)$'
    $rows = @(for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i].TrimEnd("`r") -match '^\s*\[InlineData\(.*\)\]\s*(//.*)?$') { $i } })
    $signature = [regex]'(?s)\[Theory[^\]]*\].*?\bpublic\s+(?:static\s+)?(?:async\s+)?[\w.<>\[\]?]+\s+(?<name>\w+)\s*\((?<params>(?:[^()]|\((?:[^()]|\([^()]*\))*\))*)\)'
    $theory = $signature.Match($text)
    if (@([regex]::Matches($text, '\[Theory\b')).Count -ne 1 -or $text -match '\[Fact\b' -or -not $theory.Success -or
        -not $rows -or $rows.Count -ne @([regex]::Matches($text, 'InlineData\(')).Count) {
        return @{ outcome = 'bad-shape'; detail = 'it must hold exactly one [Theory], no [Fact], and one [InlineData(...)] per line' }
    }
    $record.rows_written = $rows.Count
    $record.rows_failed = 0
    $sourced = @($rows | Where-Object { $lines[$_].TrimEnd("`r") -match '\)\]\s*//\s*\S' })
    $record.rows_without_source = $rows.Count - $sourced.Count
    if (-not $sourced) { return @{ outcome = 'bad-shape'; detail = 'no row names the source of its expected value in a comment' } }

    # For this one run each row carries its number, so that a failure names its row whatever its values look like.
    $run = New-Object Collections.Generic.List[string]
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($rows -notcontains $i) { $run.Add($lines[$i]) }
        elseif ($sourced -contains $i) {
            $null = $lines[$i].TrimEnd("`r") -match $rowPattern
            $run.Add("$($Matches['start']), $($i + 1)$($Matches['end'])")
        }
    }
    $copy = $run -join "`n"
    $at = $signature.Match($copy).Groups['params']
    $copy = $copy.Insert($at.Index + $at.Length, ', int bvaRow')
    [IO.File]::WriteAllText($path, "#pragma warning disable xUnit1026, IDE0060`n$copy", $encoding)
    $check = Invoke-Check $Worktree $project
    [IO.File]::WriteAllBytes($path, $bytes)

    $name = $theory.Groups['name'].Value
    $class = [regex]::Match($text, '\bclass\s+(\w+)').Groups[1].Value
    $v = @{ check = $check; tests = @($name) }
    if ($check.BuildFailed) { $v.outcome = 'build-failed'; $v.detail = 'it does not build'; return $v }
    # Any failure counts here, an unhandled exception at a boundary too.
    $failed = @{}
    foreach ($line in $check.Lines) {
        if ("$line" -match "^\s*FAILING [\w.+``]*\b$class[.+]$name\(.*bvaRow: (\d+)\): (.*)$") { $failed[[int]$Matches[1] - 1] = $Matches[2] }
    }
    $record.rows_failed = $failed.Count
    if (-not $failed.Count) {
        if (@($check.Failures | Where-Object { $_.Method -eq $name })) { $v.outcome = 'bad-shape'; $v.detail = 'the theory fails as a whole' }
        elseif ($check.Exit -ne 0 -and -not $check.Failures -and -not $check.FormatFailed) { $v.outcome = 'crashed'; $v.detail = 'the test run failed and named no test' }
        else {
            $v.outcome = 'all-pass'; $v.detail = 'every row passes, so the file is dropped'
            Remove-Item -LiteralPath $Patch
            $record.Remove('patch')
        }
        return $v
    }
    $kept = @(for ($i = 0; $i -lt $lines.Count; $i++) { if ($rows -notcontains $i -or $failed.ContainsKey($i)) { $lines[$i] } })
    [IO.File]::WriteAllText($path, ($kept -join "`n"), $encoding)
    if ($check.FormatFailed -and -not $CheckCommand) {
        Push-Location $Worktree
        try { & dotnet format "tests/$project/$project.csproj" --include $Changed[0] --no-restore -v q | Out-Null }
        finally { Pop-Location }
    }
    Invoke-Git -C $Worktree add -A
    Invoke-Git -C $Worktree diff --cached --binary --no-renames "--output=$Patch" $SanBase
    $v.outcome = 'verified'
    $v.detail = @($failed.Keys | Sort-Object | ForEach-Object { "$($lines[$_].Trim()) -> $($failed[$_])" }) -join "`n"
    $v
}

# --- One batch -----------------------------------------------------------------------------------------------------

function Invoke-Batch($Seed) {
    $done = $records["bva|$($Seed.id)|test|1"]
    $base = if ($done) { $done.base } else { "$(Invoke-Git -C $RepoRoot rev-parse HEAD)" }
    $san = New-TempCommit $base '' $Seed.id
    $item = @{ phase = 'bva'; candidate = $Seed.id; file = $Seed.source; base = $base; extra = @{ project = $Seed.project; seed = "$($Seed.class).$($Seed.method)" } }
    $new = "tests/$($Seed.project)/Bva$($Seed.id)$($Seed.class)"
    if ($new -notmatch 'Tests$') { $new += 'Tests' }
    $new += '.cs'
    $prompt = @"
Boundary value analysis on one test of $ProjectDescription.
Seed test: $($Seed.method) in $($Seed.file) (line $($Seed.line)). The code it tests is mainly in $($Seed.source).

Keep this small: you have little room, and a run that reads or thinks too long ends with nothing.
- Read at most 6 files, a large one only in part (find the lines with Grep, then Read with offset and limit): the seed test, the member it calls, and what gives that member's expected values.
- Do not read .specify or tests/README.md; the rules you need are here. Do not reason about other members, or about other inputs.

1. Take only the input the seed test is about (the value or size it was written to check). List its boundaries: just below, at, and just above (zero, one, empty, the first and last index, the largest count, NaN and so on).
2. Search with Grep for tests of the same member, and drop the variants they already cover.
3. Write the uncovered ones as ONE [Theory] method in ONE new file, $new, one [InlineData(...)] on each line with literal values, at most 8 rows. Change no existing file, and write no [Fact]. Write the file as soon as you have the rows; do not polish it first.

Each row's expected value needs a source: a doc comment, a spec under specs/, or a guard in the code. Name it in a comment at the end of that line, for example: [InlineData(0, 0)] // source: doc comment of Clamp
Never take an expected value from what the code happens to compute. A case with no source is not a row: put it in your answer on its own line, as
QUESTION: the input - what should happen?

The test must call the code (never read source text), take under 0.1 s (no large arrays or counts), use no graphics device, and have no Trait. Write American English. An expected exception is asserted with Assert.Throws.
You cannot run commands: your file is built and run for you. If every variant is already covered, write no file.
"@
    $write = Invoke-Stage $item 'test' 1 $prompt $san ''
    if (-not $write) { return }
    if ($write.outcome -eq 'build-failed') {
        $write = Invoke-Stage $item 'test' 2 ($prompt + (Get-Feedback $write)) $san ''
        if (-not $write) { return }
    }
    if ($write.outcome -ne 'verified') { return }

    $withTest = New-TempCommit $san $write.patch "$($Seed.id) test"
    $report = "These rows of a new theory $($write.tests -join ', ') fail, each followed by the failure:`n$($write.detail)`n`nThe patch that adds it:`n$(Get-Content $write.patch -Raw -Encoding UTF8)"
    $prompt = @"
New boundary tests of $($Seed.source), part of $ProjectDescription, fail. Such tests are often wrong: try to refute them. Do not change any file.

$report

For each row: does the source named in its comment really give that expected value? Can a user of the program reach the input, through a caller in this program? Use Grep to find the callers. Do not accept any claim about how .NET behaves, neither the test's nor your own memory of it: verify it in the code or documentation you can read, and if you cannot, do not rest the verdict on it.
It is REAL only if at least one row's expected value is right by its source and a user can reach its input.

Answer in exactly this form, and nothing else:
VERDICT: REAL or NOT REAL
REASON: one or two sentences
CALLER: the file and method that pass the input in, or none
"@
    $item.base = $write.base
    $verdict = Invoke-Stage $item 'verify' 1 $prompt $withTest ''
    if (-not $verdict -or $verdict.outcome -ne 'REAL') { return }

    $second = if ($verdict.answer -and (Test-Path $verdict.answer)) { "`nA second look said:`n$(Get-Content $verdict.answer -Raw -Encoding UTF8)" } else { '' }
    $prompt = @"
Boundary tests in tests/$($Seed.project)/ fail because of a bug in this program. Fix the bug in src/. Do not change anything under tests/.

$report
$second
Fix the cause, not only the values the rows try. Change as little as you can. Run this until it passes: powershell -NoProfile -File $CheckScript -Only $($Seed.project)
Then answer with one sentence saying what you changed.
"@
    $tests = @($write.tests)
    $fix = Invoke-Stage $item 'fix' 1 $prompt $withTest $Seed.project $san $tests
    if (-not $fix) { return }
    if ($fix.outcome -notin 'verified', 'error') { $null = Invoke-Stage $item 'fix' 2 ($prompt + (Get-Feedback $fix)) $withTest $Seed.project $san $tests }
}

# --- Report --------------------------------------------------------------------------------------------------------

function Write-Report([string]$Status) {
    $used = ($earlier + $clock.Elapsed.TotalMinutes) / 60
    $lines = @('# Qwen boundary value analysis', '', "$Model, context $Context. Updated $(Get-Date -Format 'yyyy-MM-dd HH:mm'). Records: results.jsonl.", '',
        ('Status: {0}. Time used {1:0.0} of {2} h ({3:0.0} h left).' -f $Status, $used, $Hours, [Math]::Max($Hours - $used, 0)), '',
        "To stop after the current stage: make the file $stopFile", '', '## Batches', '',
        '| Seed | Minutes | Variants written | Failed | Verdict | Fix |', '|---|---|---|---|---|---|')
    $ready = @(); $questions = @(); $errors = @()
    foreach ($group in @($records.Values | Group-Object candidate)) {
        $all = @($group.Group)
        $write = $all | Where-Object { $_.stage -eq 'test' } | Select-Object -Last 1
        $verdict = $all | Where-Object { $_.stage -eq 'verify' } | Select-Object -Last 1
        $fix = $all | Where-Object { $_.stage -eq 'fix' } | Select-Object -Last 1
        $minutes = ($all | Measure-Object minutes -Sum).Sum + ($all | Measure-Object verify_minutes -Sum).Sum
        $lines += '| {0} {1} | {2:0.0} | {3} | {4} | {5} | {6} |' -f $group.Name, $write.seed, $minutes, [int]$write.rows_written,
        [int]$write.rows_failed, $(if ($verdict) { $verdict.outcome } elseif ($write.outcome -eq 'verified') { 'not checked yet' } else { $write.outcome }),
        $(if ($fix) { $fix.outcome } else { '-' })
        if ($write.outcome -eq 'verified' -and $verdict.outcome -eq 'REAL') {
            $line = "- $($group.Name) $($write.seed): test $(Split-Path -Leaf $write.patch)"
            if ($fix.outcome -eq 'verified') { $line += ", fix $(Split-Path -Leaf $fix.patch)" } else { $line += ', no verified fix' }
            $ready += $line
        }
        foreach ($record in @($all | Where-Object { $_.stage -eq 'test' -and $_.answer -and (Test-Path $_.answer) })) {
            foreach ($m in [regex]::Matches([IO.File]::ReadAllText($record.answer), '(?m)^[\s*-]*QUESTION:\s*(.+?)\s*$')) {
                $questions += "- $($group.Name): $($m.Groups[1].Value)"
            }
        }
        $errors += @($all | Where-Object { $_.outcome -eq 'error' } | ForEach-Object { "- $($_.candidate) $($_.stage): $($_.detail)" })
    }
    $lines += '', '## Ready for review', '',
    "Patches are in $(Join-Path $Out 'patches'), against the base commit; the fix patch goes on top of the test patch (git apply). Only the seed's test project was checked.", ''
    $lines += $ready
    $lines += '', '## Questions with no source', ''
    $lines += @($questions | Select-Object -Unique)
    if ($errors) { $lines += @('', '## Errors (tried again on resume)', '') + $errors }
    # A reader holding the file open must not end the run.
    try { [IO.File]::WriteAllText((Join-Path $Out 'report.md'), ($lines -join "`n") + "`n", $utf8) }
    catch { Write-Host "qwen-bva: report.md not written: $_" }
}

# --- Run -----------------------------------------------------------------------------------------------------------

$seeds = @(Get-Seeds | Select-Object -First $Count)
Write-Host "qwen-bva: $($seeds.Count) seeds in $seedFile"
if ($SelectOnly) { return }

# The desktop app's install does not put claude on the PATH.
if (-not $ClaudePath) {
    $ClaudePath = 'claude'
    if (-not (Get-Command claude -ErrorAction SilentlyContinue)) {
        $exe = Get-Item (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages\Anthropic.ClaudeCode_*\claude.exe') -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($exe) { $ClaudePath = $exe.FullName }
    }
}

# The latest record of each stage attempt, in the order first made.
$records = [ordered]@{}
if (Test-Path $results) {
    foreach ($line in Get-Content $results -Encoding UTF8) {
        # A line cut short by a killed run is that stage not done.
        try { $r = $line | ConvertFrom-Json } catch { continue }
        $records["$($r.phase)|$($r.candidate)|$($r.stage)|$($r.attempt)"] = $r
    }
}
$earlier = Get-SpentMinutes
$tempCommits = @{}
$baselines = @{}
$errorsInARow = 0

Write-Host "qwen-bva: to stop after the current stage, make the file $stopFile"
# The project's own variables for the run (for example one that keeps the GPU shut, one that ends a hung test), put back afterwards.
$savedEnvironment = @{}
foreach ($name in $ChildEnvironment.Keys) {
    $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name)
    [Environment]::SetEnvironmentVariable($name, "$($ChildEnvironment[$name])")
}
try {
    foreach ($seed in $seeds) {
        if (-not (Test-Continue 'bva')) { break }
        try { Invoke-Batch $seed }
        catch {
            Write-Host "qwen-bva: $($seed.id) failed: $_"
            Add-Content (Join-Path $Out 'errors.txt') "$($seed.id): $_"
            $errorsInARow++
        }
    }
} finally {
    foreach ($name in $savedEnvironment.Keys) { [Environment]::SetEnvironmentVariable($name, $savedEnvironment[$name]) }
    Remove-Runs
    Write-Report 'finished'
}
if ($errorsInARow -ge 3) { Write-Host 'qwen-bva: ended after 3 errors in a row; see report.md' }
Write-Host "qwen-bva: finished. Report: $(Join-Path $Out 'report.md')"
