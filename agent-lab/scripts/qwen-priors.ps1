<#
.SYNOPSIS
  How often Qwen's reports turned out real, by source area and by triage priority.
.DESCRIPTION
  Reads -Triage (default <DataRoot>\Qwen_Triage.md; -DataRoot defaults to <agent-lab>\data\<leaf name of -RepoRoot, lower case>). A row with status fixed counts as real, false as not real;
  duplicate, parked and unchecked rows are left out. Only rows from -From on are used, so the
  count can be limited to a batch that one checker labeled under one set of rules.
#>
param(
    [string]$Triage,
    [string]$RepoRoot,
    [string]$DataRoot,
    [int]$From = 1,
    [Parameter(Mandatory)][string]$Out
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'lab-paths.ps1')
if (-not $Triage) {
    $Triage = Join-Path (Resolve-DataRoot -RepoRoot $RepoRoot -DataRoot $DataRoot -LabRoot (Split-Path -Parent $PSScriptRoot)) 'Qwen_Triage.md'
}

$rows = foreach ($line in Get-Content $Triage -Encoding UTF8) {
    if ($line -notmatch '^\| (\d+) \|') { continue }
    $c = $line.Split('|') | ForEach-Object { $_.Trim() }
    # c[0] is empty (before the first bar): 1 Q, 2 Pri, 3 file, 7 status.
    if ([int]$c[1] -lt $From -or $c.Count -lt 8) { continue }
    if ($c[7] -notin 'fixed', 'false') { continue }
    $area = if ($c[3] -match '^src/([^/]+)/') { $Matches[1] } else { 'other' }
    [pscustomobject]@{ Area = $area; Priority = $c[2]; Real = ($c[7] -eq 'fixed') }
}
$rows = @($rows)

function Get-Table([string]$title, [string]$by) {
    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add("| $title | Checked | Real | Rate |")
    $lines.Add('|---|---|---|---|')
    $groups = $rows | Group-Object $by | Sort-Object { - @($_.Group | Where-Object Real).Count / $_.Count }, Name
    foreach ($g in $groups) {
        $real = @($g.Group | Where-Object Real).Count
        $rate = [math]::Round(100 * $real / $g.Count)
        $lines.Add("| $($g.Name) | $($g.Count) | $real | $rate% |")
    }
    $lines
}

$o = [System.Collections.Generic.List[string]]::new()
$o.Add("Reports that Floyd labeled as real or not real, from question $From on ($($rows.Count) reports). Duplicates and unchecked reports are left out.")
$o.Add('')
$o.Add('**By source area**')
$o.Add('')
$o.AddRange([string[]](Get-Table 'Area' 'Area'))
$o.Add('')
$o.Add('**By triage priority**')
$o.Add('')
$o.AddRange([string[]](Get-Table 'Priority' 'Priority'))
Set-Content -Path $Out -Value $o -Encoding UTF8
