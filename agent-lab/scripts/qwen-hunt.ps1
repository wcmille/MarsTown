<#
.SYNOPSIS
  Have a local model look for bugs in the most changed source files, one file at a time, and log what it reports.
.DESCRIPTION
  qwen-hunt.ps1 -RepoRoot <project repository> -Model <ollama model> -Harness <claude|gemini> [-DataRoot <folder>] [-Hours 8] [-Since '2 weeks ago']
  Takes the src/*.cs files of -Base by the number of commits that touched them since -Since, and runs local-agent.ps1
  on each, a file longer than -PartLines in parts of that many lines, so that one run stays inside the context (a last part of -TailLines or fewer joins the one before it; a failed longer part is marked as such). The
  log is written after every run, so it can be read while the hunt runs. A file or part is skipped until the file
  changes again; a failed run is tried again next time.
  -Files takes these files, in this order, in place of the most changed ones.
  Without -LogPath the log is <DataRoot>\Qwen_Findings_<yyyy-mm-dd>.md, one for each day, and the files of earlier days
  still count for what is checked and for the report numbers. -DataRoot defaults to <agent-lab>\data\<leaf name of -RepoRoot,
  lower case>. Expects of the project: a git repository (-Base, default main) whose sources are src/*.cs.
  To stop: make the stop file (the current run is finished first), or press Ctrl+C (the current run is lost, and
  its worktree and branch local-agent/<time> stay). No file is started while GPU tests hold the lock file -GpuLock (default dev_tools/.gpu.lock, relative to each worktree).
  -Only takes files, or parts as "file lines 301-600", and checks only the parts that overlap them. Rules in
  -RulesPath under "## <file>" tell the model what that file is meant to do.
  Nothing is committed. Every report is unchecked until someone reproduces it.
#>
param(
    [Parameter(Mandatory = $true)][string]$Model,
    [Parameter(Mandatory = $true)][ValidateSet('claude', 'gemini')][string]$Harness,
    [double]$Hours = 8,
    [string]$Since = '2 weeks ago',
    [string]$Base = 'main',
    [int]$Context = 131072,
    [double]$TimeLimitMinutes = 15,
    [int]$PartLines = 300,
    [int]$TailLines = 50,
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string]$DataRoot,
    [string]$GpuLock = 'dev_tools\.gpu.lock',
    [string]$ProjectDescription = 'a software program',
    [string]$LogPath,
    [string]$StopFile,
    [string]$Runner,
    [string]$ClaudePath = '',
    [int]$WaitSeconds = 60,
    [string[]]$Only,
    [string[]]$Files,
    [string]$RulesPath
)
$ErrorActionPreference = 'Stop'
# Not defaults of the parameters: with powershell -File, Windows PowerShell has no $PSScriptRoot there.
. (Join-Path $PSScriptRoot 'lab-paths.ps1')
$DataRoot = Resolve-DataRoot -RepoRoot $RepoRoot -DataRoot $DataRoot -LabRoot (Split-Path -Parent $PSScriptRoot)
if (-not $StopFile) { $StopFile = Join-Path $DataRoot 'qwen-hunt.stop' }
# No rules unless named: with them and tighter wording the model found fewer known bugs (Qwen notes 2026-12-19).
if (-not $Runner) { $Runner = Join-Path $PSScriptRoot 'local-agent.ps1' }
$clock = [Diagnostics.Stopwatch]::StartNew()
$utf8 = New-Object Text.UTF8Encoding $false

# The desktop app's install does not put claude on the PATH.
if (-not $ClaudePath) {
    $ClaudePath = 'claude'
    if (-not (Get-Command claude -ErrorAction SilentlyContinue)) {
        $found = Get-Item (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages\Anthropic.ClaudeCode_*\claude.exe') -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($found) { $ClaudePath = $found.FullName }
    }
}

function Get-LogPath {
    if ($LogPath) { return $LogPath }
    Join-Path $DataRoot "Qwen_Findings_$(Get-Date -Format yyyy-MM-dd).md"
}

# Every log this hunt's findings could be in.
function Get-Logs {
    if ($LogPath) { return @($LogPath | Where-Object { Test-Path $_ }) }
    @(Get-ChildItem (Join-Path $DataRoot 'Qwen_Findings*.md') -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
}

function Add-Log([string]$Text) {
    $path = Get-LogPath
    if (-not (Test-Path $path)) {
        New-Item -ItemType Directory -Path (Split-Path -Parent $path) -Force | Out-Null
        [IO.File]::AppendAllText($path, "# Qwen findings`n`nReports from a local model (agent-lab qwen-hunt.ps1). None is true until reproduced. " +
            "Each report's status is in Qwen_Triage.md.`n", $utf8)
    }
    [IO.File]::AppendAllText($path, $Text + "`n", $utf8)
}

. (Join-Path $PSScriptRoot 'qwen-parts.ps1')

function Test-Wanted([string]$File, [int]$First, [int]$Last) {
    if (-not $Only) { return $true }
    foreach ($name in $Only) {
        if ($name -notmatch '^(?<file>.+?)(?: lines (?<first>\d+)-(?<last>\d+))?$' -or $Matches['file'] -ne $File) { continue }
        if (-not $Matches['first'] -or ([int]$Matches['first'] -le $Last -and [int]$Matches['last'] -ge $First)) { return $true }
    }
    $false
}

function Get-Rules([string]$File) {
    if (-not $RulesPath -or -not (Test-Path $RulesPath)) { return '' }
    $section = [regex]::Match([IO.File]::ReadAllText($RulesPath), '(?ms)^## ' + [regex]::Escape($File) + '[ \t]*\r?$(.*?)(?=^## |\z)')
    $rules = $section.Groups[1].Value.Trim()
    if (-not $rules) { return '' }
    "`nThe program is meant to behave as follows, so none of this is a bug:`n$rules`n"
}

function Test-TimeLeft { $clock.Elapsed.TotalHours -lt $Hours -and -not (Test-Path $StopFile) }

# A test run in any worktree takes the card.
function Test-GpuBusy {
    $trees = @(git -C $RepoRoot worktree list --porcelain | Where-Object { $_ -like 'worktree *' } | ForEach-Object { $_.Substring(9) })
    @($trees | Where-Object { $GpuLock -and (Test-Path (Join-Path $_ $GpuLock)) }).Count -gt 0
}

Remove-Item $StopFile -ErrorAction SilentlyContinue

$counts = @{}
git -C $RepoRoot log "--since=$Since" --format= --name-only $Base -- 'src/*.cs' |
    Where-Object { $_ } | ForEach-Object { $counts[$_] = 1 + $counts[$_] }
$order = if ($Files) { $Files } else { @($counts.Keys | Sort-Object @{ Expression = { $counts[$_] }; Descending = $true }, @{ Expression = { $_ } }) }

$done = 0
$parts = foreach ($file in $order) {
    $ErrorActionPreference = 'Continue'
    $blob = git -C $RepoRoot rev-parse --verify -q "${Base}:$file"
    $ErrorActionPreference = 'Stop'
    if (-not $blob) { continue }   # deleted since
    $length = @(git -C $RepoRoot cat-file blob $blob).Count
    $ranges = @(Get-PartRanges $length $PartLines $TailLines)
    if ($ranges.Count -eq 1) {
        if (-not (Test-Wanted $file 1 $length)) { continue }
        [pscustomobject]@{ File = $file; Blob = $blob; Name = $file; Lines = $length; Scope = "Find bugs in one file: $file."
            Read = 'Read the whole file with the Read tool.' }
        continue
    }
    foreach ($range in $ranges) {
        $first = $range.First
        $last = $range.Last
        if (-not (Test-Wanted $file $first $last)) { continue }
        [pscustomobject]@{ File = $file; Blob = $blob; Name = "$file lines $first-$last"; Lines = $last - $first + 1
            Scope = "Find bugs in part of one file: $file, lines $first to $last."
            Read = "Read those lines with the Read tool (offset $first), and on to the end of a method that starts in them. Judge only the methods that start in those lines; other runs cover the rest." }
    }
}
foreach ($part in $parts) {
    $file = $part.File
    while ((Test-TimeLeft) -and (Test-GpuBusy)) {
        Write-Host "qwen-hunt: waiting, GPU tests are running"
        Start-Sleep -Seconds $WaitSeconds
    }
    if (-not (Test-TimeLeft)) { break }

    $mark = "Checked: $($part.Name) @ $($part.Blob)"
    $logs = Get-Logs
    if ($logs -and (Select-String -LiteralPath $logs -SimpleMatch $mark -Quiet)) { continue }

    $commit = git -C $RepoRoot rev-parse --short $Base
    Write-Host "qwen-hunt: $($part.Name) ($([int]$counts[$file]) commits)"
    $task = @"
$($part.Scope) It is part of $ProjectDescription. Do not change any file.
$(Get-Rules $file)
1. $($part.Read)
2. Where the code calls something whose behavior matters, find it with Grep and read only the lines you need, in at most 4 other files. Do not guess what it does.
3. Go through each public method against this checklist:
   - Numbers: rounding that should carry into the next unit, division by zero, NaN, pixels with no data counted in an average.
   - Text: the computer's language setting changing how numbers are read or written, upper and lower case, relative paths.
   - Files: a missing, empty, hand-edited or unreadable file; links and junctions; a file written again.
   - State: a fallback that leaves two values out of step, a stored result that a later change does not invalidate, order that should or should not matter.
4. Report at most 3 bugs, the most certain first. Report only what you can show with a concrete input. A style point or a missing null check that no caller can reach is not a bug.

Answer in exactly this form for each bug, and nothing else:

FINDING
SUMMARY: one plain sentence saying what the user would see go wrong
METHOD: the method name
LINE: the line, copied from the file
INPUT: a concrete input or sequence of events
CALLER: the file and method that pass that input in
EXPECTED: what the program should do
ACTUAL: what it does

If you find no bug you can show, answer only: NO BUG
"@
    $run = $null
    # The model's words come through a pipe, which Windows PowerShell reads in the console's own code page.
    $encoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = $utf8
        $run = & $Runner -Task $task -Model $Model -Harness $Harness -Context $Context -TimeLimitMinutes $TimeLimitMinutes `
            -RepoRoot $RepoRoot -Base $Base -ClaudePath $ClaudePath
        $answer = "$($run.Result)"
        $failed = [bool]$run.Failed
    } catch {
        $answer = "$_"
        $failed = $true
    } finally {
        [Console]::OutputEncoding = $encoding
    }

    $findings = @([regex]::Split($answer, '(?m)^\s*FINDING\s*$') | Select-Object -Skip 1 |
            ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $when = "$(Get-Date -Format 'yyyy-MM-dd HH:mm'), $Model, commit $commit, $($run.Minutes) min"
    if (-not $failed -and ($findings -or $answer -match 'NO BUG')) {
        $text = "`n## $($part.Name)`n`n$mark`n$when, $($findings.Count) reported"
        $number = 0
        foreach ($match in @(if ($logs) { Select-String -LiteralPath $logs -Pattern '^### Q-(\d+)' })) {
            $number = [Math]::Max($number, [int]$match.Matches[0].Groups[1].Value)
        }
        foreach ($finding in $findings) {
            $number++
            $text += "`n`n### Q-$number`n`n" + '```text' + "`n$finding`n" + '```'
        }
    } else {
        $long = if ($part.Lines -gt $PartLines) { ", $($part.Lines) lines, over the usual $PartLines" }
        $text = "`n## $($part.Name)`n`nNot checked, to be tried again: $when$long`n`n" + '```text' + "`n$answer`n" + '```'
    }
    Add-Log $text
    $done++
    Write-Host "qwen-hunt: logged $($findings.Count) reports after $([math]::Round($clock.Elapsed.TotalHours, 1)) h"

    if ($run.Worktree) {
        $ErrorActionPreference = 'Continue'
        git -C $RepoRoot worktree remove --force $run.Worktree 2>$null
        git -C $RepoRoot branch -q -D $run.Branch 2>$null
        $ErrorActionPreference = 'Stop'
    }
}
Write-Host "qwen-hunt: finished, $done runs. Log: $(Get-LogPath)"

