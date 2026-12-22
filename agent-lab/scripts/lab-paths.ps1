# Shared by the agent-lab scripts (dot-sourced): where a project's data lives.
# A project's results stay in the project, never in the lab or in the repository the lab came with.
# Resolve-DataRoot returns -DataRoot if given, else docs\agent-lab in the main checkout of -RepoRoot (so a worktree's
# results are not lost with the worktree).
function Resolve-DataRoot {
    param([string]$RepoRoot, [string]$DataRoot)
    if ($DataRoot) { return $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($DataRoot) }
    if (-not $RepoRoot) { throw 'agent-lab: name the project with -RepoRoot, or its data folder with -DataRoot.' }
    $root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($RepoRoot).TrimEnd('\', '/')
    if (Test-Path (Join-Path $root '.git')) {
        $common = & git -C $root rev-parse --path-format=absolute --git-common-dir
        if ($LASTEXITCODE -eq 0 -and $common) { $root = [IO.Path]::GetFullPath((Split-Path -Parent "$common".Trim())) }
    }
    Join-Path $root 'docs\agent-lab'
}

# A project's own arguments, kept once in <DataRoot>\lab-project.psd1 (a hashtable of parameter name = value) so that no
# caller has to retype them. Returns an empty hashtable when the project has no such file.
function Get-LabProjectSettings {
    param([Parameter(Mandatory = $true)][string]$DataRoot)
    $file = Join-Path $DataRoot 'lab-project.psd1'
    if (-not (Test-Path $file)) { return @{} }
    Import-PowerShellDataFile $file
}

# Sets, in the calling script's scope, each setting that names one of its -Parameters and that the caller did not pass
# (-BoundParameters). An argument on the command line always wins. Returns the names it set.
function Set-LabProjectDefaults {
    param(
        [Parameter(Mandatory = $true)][System.Collections.IDictionary]$Settings,
        [Parameter(Mandatory = $true)][System.Collections.IDictionary]$BoundParameters,
        [Parameter(Mandatory = $true)][System.Collections.IDictionary]$Parameters
    )
    foreach ($name in @($Settings.Keys | Sort-Object)) {
        if (-not $Parameters.ContainsKey($name) -or $BoundParameters.ContainsKey($name)) { continue }
        Set-Variable -Name $name -Value $Settings[$name] -Scope 1
        $name
    }
}
