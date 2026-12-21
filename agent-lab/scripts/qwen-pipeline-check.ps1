# Runs the check of one worktree, for qwen-pipeline.ps1. Returns exit, lines and when it ended; with -Result they are
# written there instead, for a check that runs in a process of its own.
param([Parameter(Mandatory = $true)][string]$Worktree, [Parameter(Mandatory = $true)][string]$Project,
    [string]$CheckScript, [string]$CheckCommand, [string]$Result)
$ErrorActionPreference = 'Continue'
# A process of its own has a console of its own; read the check's words as the pipeline does.
if ($Result) { [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false }
$global:LASTEXITCODE = 0
$problem = ''
$lines = @()
try {
    if ($CheckCommand) {
        $lines = @(& $CheckCommand -Worktree $Worktree -Project $Project)
    } else {
        Push-Location $Worktree
        try { $lines = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $CheckScript -Only $Project) }
        finally { Pop-Location }
    }
} catch {
    if (-not $Result) { throw }
    $problem = "$_"
}
$run = [pscustomobject]@{ exit = $LASTEXITCODE; lines = @($lines | ForEach-Object { "$_" }); ended = (Get-Date).ToString('o'); error = $problem }
if (-not $Result) { return $run }
# Written whole or not at all.
[IO.File]::WriteAllText("$Result.tmp", ($run | ConvertTo-Json -Compress -Depth 3), (New-Object Text.UTF8Encoding $false))
Move-Item -LiteralPath "$Result.tmp" -Destination $Result -Force
