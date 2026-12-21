# Shared by the agent-lab scripts (dot-sourced): where a project's data lives.
# Resolve-DataRoot returns -DataRoot if given, else <lab>\data\<leaf name of -RepoRoot, lower case>.
function Resolve-DataRoot {
    param([string]$RepoRoot, [string]$DataRoot, [Parameter(Mandatory = $true)][string]$LabRoot)
    if ($DataRoot) { return $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($DataRoot) }
    if (-not $RepoRoot) { throw 'agent-lab: name the project with -RepoRoot, or its data folder with -DataRoot.' }
    $leaf = (Split-Path -Leaf $RepoRoot.TrimEnd('\', '/')).ToLowerInvariant()
    Join-Path $LabRoot "data\$leaf"
}
