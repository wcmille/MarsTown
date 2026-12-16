<#
.SYNOPSIS
  Remove merged worktree-agent-* worktrees and their branches.
.DESCRIPTION
  clean-merged.ps1 [-Base <branch>] [-Apply]
  Lists each worktree whose branch is named worktree-agent-* and says what it would do.
  Removes it only when -Apply is given, the branch is merged into -Base (default HEAD), the worktree
  has no uncommitted or untracked files and is not locked. Uses `git worktree remove` and `git branch -d`
  without force; it never uses -D. Run it from the orchestrator's worktree.
#>
param([string]$Base = 'HEAD', [switch]$Apply)
$ErrorActionPreference = 'Stop'
$here = (git rev-parse --show-toplevel).Trim()
$lines = git worktree list --porcelain
$entries = @(); $cur = $null
foreach ($l in $lines) {
    if ($l -like 'worktree *') { $cur = @{ Path = $l.Substring(9); Branch = ''; Locked = $false }; $entries += $cur }
    elseif ($l -like 'branch *') { $cur.Branch = $l.Substring(7) -replace '^refs/heads/', '' }
    elseif ($l -like 'locked*') { $cur.Locked = $true }
}
$mode = if ($Apply) { 'apply' } else { 'dry run' }
Write-Host "clean-merged ($mode), base $Base"
$count = 0
foreach ($e in $entries) {
    if ($e.Branch -notlike 'worktree-agent-*') { continue }
    $count++
    $why = ''
    $samePath = ([IO.Path]::GetFullPath($e.Path)).TrimEnd('\', '/') -ieq ([IO.Path]::GetFullPath($here)).TrimEnd('\', '/')
    if ($samePath) { $why = 'is the current worktree' }
    elseif ($e.Locked) { $why = 'locked' }
    else {
        git merge-base --is-ancestor $e.Branch $Base 2>$null
        if ($LASTEXITCODE -ne 0) { $why = 'not merged into base' }
        elseif (-not (Test-Path $e.Path)) { $why = 'folder missing (run git worktree prune)' }
        elseif (git -C $e.Path status --porcelain) { $why = 'uncommitted or untracked files' }
    }
    if ($why) { Write-Host "skip   $($e.Branch): $why"; continue }
    if (-not $Apply) { Write-Host "would remove $($e.Branch) at $($e.Path)"; continue }
    git worktree remove $e.Path
    if ($LASTEXITCODE -ne 0) { Write-Host "skip   $($e.Branch): git worktree remove refused"; continue }
    git branch -d $e.Branch | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host "kept branch $($e.Branch): git branch -d refused"; continue }
    Write-Host "removed $($e.Branch)"
}
if ($count -eq 0) { Write-Host 'no worktree-agent-* worktrees' }
