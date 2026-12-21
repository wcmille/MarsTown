<#
.SYNOPSIS
  Has a local model double-check bug reports already in a findings file, one report at a time.
.DESCRIPTION
  qwen-check.ps1 -RepoRoot <project repository> -Harness claude [-Findings <file>] [-Out <file>] [-DataRoot <folder>] [-Numbers 98,99,...]
  -Findings defaults to the newest <DataRoot>\Qwen_Findings_*.md, -Out to <DataRoot>\Qwen_Check\qwen_<date of that file>.md.
  -DataRoot defaults to <agent-lab>\data\<leaf name of -RepoRoot, lower case>. Expects of the project: a git repository (-Base).
  Each report is one fresh local-agent.ps1 run that tries to refute it and answers VERDICT: REAL or NOT REAL, with a reason
  and the caller that passes the input in. The model runs on a temporary commit of -Base without the files -HidePaths names
  (default: docs/Qwen_*, the orchestration and notes files), so it cannot read any earlier verdict. It changes nothing and commits nothing.
  -Out gets one block, "## Q-n", for each report as it finishes; only this script writes there, so a partial report from
  another worker never races it. Reports already in -Out are not run again, so the same command resumes.
  -Numbers sets which reports and their order (default: every report in the file, in file order).
  To stop: make the file stop next to -Out (the current report is finished first). The run also ends after -Hours, or after
  three runs in a row that fail.
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('claude', 'gemini')][string]$Harness,
    [string]$Model = 'qwen3.8:27b',
    [string]$Findings,
    [string]$Out,
    [int[]]$Numbers,
    [string]$Base = 'HEAD',
    [double]$Hours = 24,
    [int]$Context = 131072,
    [double]$TimeLimitMinutes = 15,
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string]$DataRoot,
    [string]$ProjectDescription = 'a software program',
    [string[]]$HidePaths = @('docs/Qwen_*', 'docs/Orchestration_*', 'docs/*_Notes_*', 'docs/Qwen_Check/*'),
    [string]$Runner,
    [string]$ClaudePath = ''
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'lab-paths.ps1')
$DataRoot = Resolve-DataRoot -RepoRoot $RepoRoot -DataRoot $DataRoot -LabRoot (Split-Path -Parent $PSScriptRoot)
if (-not $Findings) {
    $newest = Get-ChildItem (Join-Path $DataRoot 'Qwen_Findings_*.md') -ErrorAction SilentlyContinue | Sort-Object Name | Select-Object -Last 1
    if (-not $newest) { throw "qwen-check: no Qwen_Findings_*.md in $DataRoot; name one with -Findings." }
    $Findings = $newest.FullName
}
if (-not $Out) { $Out = Join-Path $DataRoot ("Qwen_Check\qwen_" + ([IO.Path]::GetFileNameWithoutExtension($Findings) -replace '^Qwen_Findings_', '') + '.md') }
if (-not $Runner) { $Runner = Join-Path $PSScriptRoot 'local-agent.ps1' }
$Findings = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Findings)
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
$stopFile = Join-Path (Split-Path -Parent $Out) 'stop'
$utf8 = New-Object Text.UTF8Encoding $false
$clock = [Diagnostics.Stopwatch]::StartNew()

# Quiet git: its warnings on stderr would otherwise end the script.
function Invoke-Git { $ErrorActionPreference = 'Continue'; & git -C $RepoRoot @args 2>$null }

# Every closed report: its number, the file it is about, and its text.
$reports = [ordered]@{}
$lines = [IO.File]::ReadAllLines($Findings, $utf8)
$file = ''; $number = 0; $body = @()
foreach ($line in $lines) {
    if ($line -match '^## (\S+)') { $file = $Matches[1] }
    elseif ($line -match '^### Q-(\d+)') { $number = [int]$Matches[1]; $body = @() }
    elseif (-not $number) { continue }
    elseif ($line -eq '```') {
        $reports["$number"] = [pscustomobject]@{ Number = $number; File = $file; Text = ($body -join "`n") }
        $number = 0
    }
    elseif ($line -notlike '```*') { $body += $line }
}
$order = if ($Numbers) { @($Numbers) } else { @($reports.Keys | ForEach-Object { [int]$_ }) }

$done = @{}
if (Test-Path $Out) {
    foreach ($line in [IO.File]::ReadAllLines($Out, $utf8)) {
        if ($line -match '^## Q-(\d+)') { $done[[int]$Matches[1]] = $true }
    }
}
$outFolder = Split-Path -Parent $Out
if ($outFolder -and -not (Test-Path $outFolder)) { New-Item -ItemType Directory -Path $outFolder -Force | Out-Null }

# The model's base: the commit without the files that hold earlier verdicts.
$index = Join-Path ([IO.Path]::GetTempPath()) ("qwen-check-" + [guid]::NewGuid().ToString('N') + '.index')
$env:GIT_INDEX_FILE = $index
try {
    Invoke-Git read-tree $Base
    $hidden = @(Invoke-Git ls-files @HidePaths)
    if ($hidden) { Invoke-Git update-index --force-remove @hidden }
    $tree = Invoke-Git write-tree
    $cleanBase = "$(Invoke-Git -c user.name=qwen-check -c user.email=qwen@localhost commit-tree $tree -p $Base -m 'qwen-check temporary')"
} finally {
    Remove-Item env:GIT_INDEX_FILE
    Remove-Item $index -ErrorAction SilentlyContinue
}
if (-not $cleanBase) { throw "qwen-check: could not make a commit on $Base." }

$failures = 0
foreach ($n in $order) {
    if ($done[$n]) { continue }
    if ((Test-Path $stopFile) -or $failures -ge 3 -or $clock.Elapsed.TotalHours -ge $Hours) { break }
    if (-not $reports.Contains("$n")) { Write-Host "qwen-check: Q-$n is not in $Findings"; continue }
    $report = $reports["$n"]
    Write-Host "qwen-check: Q-$n $($report.File)"
    $prompt = @"
A bug has been reported in $($report.File), part of $ProjectDescription. Such reports are often wrong: try to refute it. Do not change any file. Do not read files in docs whose names start with Qwen_.

The report:
$($report.Text)

Read the code it names. Use Grep to find every caller that could pass the input it describes, and read what those callers already guard against. It is REAL only if a caller in this program can pass that input and the user would see something wrong.

Answer in exactly this form, and nothing else:
VERDICT: REAL or NOT REAL
REASON: one or two sentences
CALLER: the file and method that pass the input in, or none
"@
    $arguments = @{ Task = $prompt; Model = $Model; Harness = $Harness; Context = $Context; TimeLimitMinutes = $TimeLimitMinutes
        RepoRoot = $RepoRoot; Base = $cleanBase; ClaudePath = $ClaudePath }
    $run = $null
    $verdict = 'error'; $detail = ''
    $timer = [Diagnostics.Stopwatch]::StartNew()
    # The model's words come through a pipe, which Windows PowerShell reads in the console's own code page.
    $encoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = $utf8
        $run = & $Runner @arguments
        $answer = "$($run.Result)"
        $found = [regex]::Matches($answer, '(?im)^\W*VERDICT\W+(NOT[ _]REAL|REAL)\b')
        if ($run.TimedOut) { $verdict = 'timeout'; $detail = $answer }
        elseif ($found.Count) { $verdict = $found[$found.Count - 1].Groups[1].Value.ToUpperInvariant() -replace '_', ' ' }
        else { $verdict = 'unparsed'; $detail = $answer }
        $reason = [regex]::Match($answer, '(?im)^\W*REASON:\s*(.*)$').Groups[1].Value.Trim()
        $caller = [regex]::Match($answer, '(?im)^\W*CALLER:\s*(.*)$').Groups[1].Value.Trim()
    } catch {
        $detail = "$_"
        Write-Host "qwen-check: $_"
    } finally {
        [Console]::OutputEncoding = $encoding
        if ($run -and $run.Worktree -and (Test-Path $run.Worktree)) { Invoke-Git worktree remove --force $run.Worktree }
        if ($run -and $run.Branch) { Invoke-Git branch -q -D $run.Branch }
    }
    $failures = if ($verdict -in 'error', 'unparsed', 'timeout') { $failures + 1 } else { 0 }
    $block = @("## Q-$n", '', "FILE: $($report.File)",
        "CHECKED: $(Get-Date -Format 'yyyy-MM-dd HH:mm'), $Model, $([Math]::Round($timer.Elapsed.TotalMinutes, 1)) min",
        "VERDICT: $verdict")
    if ($reason) { $block += "REASON: $reason" }
    if ($caller) { $block += "CALLER: $caller" }
    if ($detail) {
        $short = ($detail -replace '\s*[\r\n]+\s*', ' ').Trim()
        if ($short.Length -gt 400) { $short = $short.Substring(0, 400) + '...' }
        $block += "DETAIL: $short"
    }
    $block += ''
    if (-not (Test-Path $Out)) {
        [IO.File]::WriteAllText($Out, "# Qwen's double check of $(Split-Path -Leaf $Findings)`n`nWritten by agent-lab qwen-check.ps1, one block for each report as it finishes. The verdicts are the model's, not facts.`n`n", $utf8)
    }
    [IO.File]::AppendAllText($Out, (($block -join "`n") + "`n"), $utf8)
}
Write-Host "qwen-check: finished after $([Math]::Round($clock.Elapsed.TotalHours, 2)) h. Out: $Out"
