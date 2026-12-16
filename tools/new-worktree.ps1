<#
.SYNOPSIS
  Start an isolated worktree: merge the orchestrator branch, restore from the local cache, build.
.DESCRIPTION
  new-worktree.ps1 <orchestrator branch>
  Runs `git merge <branch> --no-stat`, `dotnet restore --source <local cache>` (no download), then a quiet build.
  Prints the head commit. Stops on a merge conflict or a failed step; exit code is that of the failed step.
#>
param([Parameter(Mandatory = $true)][string]$Branch)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

function Step([string]$Label, [scriptblock]$Run) {
    & $Run
    if ($LASTEXITCODE -ne 0) { Write-Host "new-worktree: ${Label} failed (exit $LASTEXITCODE)"; exit $LASTEXITCODE }
    Write-Host "${Label}: ok"
}

if (git status --porcelain) { Write-Host 'new-worktree: uncommitted changes; commit or set them aside first.'; exit 2 }
Step 'merge' { git merge $Branch --no-stat }
$sln = Get-ChildItem -Path $root -Filter *.sln | Select-Object -First 1
if (-not $sln) { Write-Host 'new-worktree: merged; no solution yet, so no restore or build.'; Write-Host ('head: ' + (git log -1 --format='%h %s')); exit 0 }
Step 'restore' { dotnet restore $sln.FullName --source (Join-Path $env:USERPROFILE '.nuget\packages') --nologo -v q }
Step 'build' { dotnet build $sln.FullName --no-restore --nologo -v q }
Write-Host ("head: " + (git log -1 --format='%h %s'))
