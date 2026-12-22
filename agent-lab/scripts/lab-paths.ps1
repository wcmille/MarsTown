# Shared by the agent-lab scripts (dot-sourced): where a project's data lives.
# Resolve-DataRoot returns -DataRoot if given, else <lab>\data\<leaf name of -RepoRoot, lower case>.
function Resolve-DataRoot {
    param([string]$RepoRoot, [string]$DataRoot, [Parameter(Mandatory = $true)][string]$LabRoot)
    if ($DataRoot) { return $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($DataRoot) }
    if (-not $RepoRoot) { throw 'agent-lab: name the project with -RepoRoot, or its data folder with -DataRoot.' }
    $leaf = (Split-Path -Leaf $RepoRoot.TrimEnd('\', '/')).ToLowerInvariant()
    Join-Path $LabRoot "data\$leaf"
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
