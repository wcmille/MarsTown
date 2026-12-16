<#
.SYNOPSIS
  Checks that the commits on a branch show test-first work. Exit 1 lists each commit that does not.

.DESCRIPTION
  For each non-merge commit on the first-parent line (the branch's own commits; commits that arrive through a merge were checked on their branch) after -Since (default: the commit in tools/tdd_check.since), up to -Head (default HEAD):
    1. A commit that changes src/ needs a test file changed in that commit or an earlier one in the range
       (tests/ or a *.Tests.ps1 file).
    2. A fix: or feat: commit that changes src/ needs a line starting "Red:" in its message: the test that failed
       first and why it failed (a missing member is not a reason).
    3. A refactor: commit that changes src/ needs a line starting "Pinned:" (or "Red:"): the tests that pin the
       behavior, and the deliberate break that made one fail.
  Documents-only commits and merges are ignored. This cannot prove the test came first; it removes the "forgot the
  tests" and "no evidence" cases. Picard runs it before merging an agent's branch:
    powershell -NoProfile -File tools/tdd_check.ps1 -Since claude/picard-roleplay-2213c1 -Head <agent branch>

.EXAMPLE
  powershell -NoProfile -File tools/tdd_check.ps1
#>
param(
    [string]$Repo = (Get-Location).Path,
    [string]$Since,
    [string]$Head = 'HEAD'
)

$ErrorActionPreference = 'Stop'

if (-not $Since) {
    $sinceFile = Join-Path $PSScriptRoot 'tdd_check.since'
    if (-not (Test-Path $sinceFile)) { Write-Error "No -Since given and $sinceFile does not exist."; exit 2 }
    $Since = (Get-Content $sinceFile -TotalCount 1).Trim()
}

function Invoke-Git { & git -C $Repo @args }

$commits = @(Invoke-Git log --first-parent --no-merges --reverse --format=%H "$Since..$Head")
$seenTests = $false
$problems = @()

foreach ($commit in $commits) {
    $short = (Invoke-Git rev-parse --short $commit).Trim()
    $message = (Invoke-Git show -s --format=%B $commit) -join "`n"
    $subject = ($message -split "`n")[0]
    $files = @(Invoke-Git diff-tree --no-commit-id --name-only -r --root $commit)

    $hasTests = [bool]($files | Where-Object { $_ -match '^tests/' -or $_ -match '\.Tests\.ps1$' })
    $hasSource = [bool]($files | Where-Object { $_ -match '^src/' -or ($_ -match '^tools/.*\.ps1$' -and $_ -notmatch '\.Tests\.ps1$') })
    if ($hasTests) { $seenTests = $true }
    if (-not $hasSource) { continue }

    if (-not $seenTests) {
        $problems += "$short $subject`n    changes source but no test was changed in this commit or an earlier one: write the test first."
    }

    if ($subject -match '^(fix|feat)(\(.*\))?!?:') {
        if ($message -notmatch '(?m)^Red:\s*\S') {
            $problems += "$short $subject`n    needs a 'Red:' line: the test that failed first and why it failed."
        }
    }
    elseif ($subject -match '^refactor(\(.*\))?!?:') {
        if ($message -notmatch '(?m)^(Pinned|Red):\s*\S') {
            $problems += "$short $subject`n    needs a 'Pinned:' line: the tests that pin the behavior and the deliberate break that made one fail."
        }
    }
}

if ($problems.Count -gt 0) {
    Write-Output "tdd_check: $($problems.Count) problem(s) in $($commits.Count) commit(s) after $Since"
    $problems | ForEach-Object { Write-Output "  $_" }
    exit 1
}

Write-Output "tdd_check: ok ($($commits.Count) commit(s) after $Since)"
exit 0
