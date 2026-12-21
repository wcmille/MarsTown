<#
.SYNOPSIS
  Compares Qwen's double check of a findings file with Floyd's, taking Floyd to be right.
.DESCRIPTION
  Reads the blocks ("## Q-n" with VERDICT, REASON, FIXED, FILE lines) of the Qwen file and of
  every floyd_*.md in the Floyd folder, and writes a report: Summary, All compared reports,
  Disagreements, then the reports only one of them has checked.
#>
param(
    [Parameter(Mandatory)][string]$Qwen,
    [Parameter(Mandatory)][string]$FloydFolder,
    [Parameter(Mandatory)][string]$Out,
    [string]$Findings,
    [string]$AnalysisShort,
    [string]$AnalysisFull,
    [string]$Priors,
    [string]$Title = 'Qwen double check against Floyd'
)

$ErrorActionPreference = 'Stop'

function Read-Blocks([string]$path) {
    $blocks = @{}
    $current = $null
    foreach ($line in Get-Content $path -Encoding UTF8) {
        if ($line -match '^## (Q-\d+)\s*$') {
            $current = @{}
            $blocks[$Matches[1]] = $current
        }
        elseif ($current -and $line -match '^(VERDICT|REASON|FILE|FIXED|OTHER):\s*(.*)$') {
            $current[$Matches[1]] = $Matches[2].Trim()
        }
    }
    $blocks
}

function Get-Number([string]$q) { [int]($q -replace '^Q-', '') }
function Test-Real([hashtable]$b) { $b.VERDICT -match '^REAL' }
function Test-NotReal([hashtable]$b) { $b.VERDICT -match '^NOT' }

# The file each report is about, from the findings file when it is given.
$fileOf = @{}
if ($Findings -and (Test-Path $Findings)) {
    $file = ''
    foreach ($line in Get-Content $Findings -Encoding UTF8) {
        if ($line -match '^## (\S+)') { $file = $Matches[1] }
        elseif ($line -match '^### (Q-\d+)') { $fileOf[$Matches[1]] = $file }
    }
}

$qb = Read-Blocks $Qwen
$floyd = @{}
foreach ($f in Get-ChildItem $FloydFolder -Filter 'floyd_*.md' | Sort-Object Name) {
    foreach ($entry in (Read-Blocks $f.FullName).GetEnumerator()) { $floyd[$entry.Key] = $entry.Value }
}

$both = @(@($floyd.Keys) | Where-Object { $qb.Contains($_) } | Sort-Object { Get-Number $_ })
$agree = @($both | Where-Object { (Test-Real $qb[$_]) -eq (Test-Real $floyd[$_]) })
$disagree = @($both | Where-Object { $agree -notcontains $_ })
$floydReal = @($both | Where-Object { Test-Real $floyd[$_] })
$floydNot = @($both | Where-Object { Test-NotReal $floyd[$_] })
$qwenFoundReal = @($floydReal | Where-Object { Test-Real $qb[$_] }).Count
$qwenClearedNot = @($floydNot | Where-Object { Test-NotReal $qb[$_] }).Count
$floydReports = @($floyd.Values)

$o = [System.Collections.Generic.List[string]]::new()
$o.Add("# $Title")
$o.Add('')
$o.Add("Floyd's verdict is taken as right. Only reports both have checked are compared.")
$o.Add('')
$o.Add('## Summary')
$o.Add('')
$o.Add("- Floyd has checked $($floyd.Count) reports: $(@($floydReports | Where-Object { Test-Real $_ }).Count) real, $(@($floydReports | Where-Object { Test-NotReal $_ }).Count) not real, $(@($floydReports | Where-Object { $_.VERDICT -match '^DUP' }).Count) duplicate.")
$o.Add("- Qwen has checked $($qb.Count) reports.")
$o.Add("- Both have checked $($both.Count); they agree on $($agree.Count) and disagree on $($disagree.Count).")
$o.Add("- Of Floyd's real bugs, Qwen found $qwenFoundReal of $($floydReal.Count). Of Floyd's not-real reports, Qwen cleared $qwenClearedNot of $($floydNot.Count).")
$o.Add('')
if ($AnalysisShort) { $o.Add('## Analysis'); $o.Add(''); $o.AddRange([string[]](Get-Content $AnalysisShort -Encoding UTF8)); $o.Add('') }
$o.Add('## All compared reports')
$o.Add('')
$o.Add('| Q | File | Qwen | Floyd | Fix |')
$o.Add('|---|---|---|---|---|')
foreach ($n in $both) {
    $name = if ($qb[$n].FILE) { $qb[$n].FILE } else { $fileOf[$n] }
    $fix = if ($floyd[$n].FIXED) { $floyd[$n].FIXED } else { 'none' }
    $o.Add("| $n | $name | $($qb[$n].VERDICT) | $($floyd[$n].VERDICT) | $fix |")
}
$o.Add('')
if ($AnalysisFull) { $o.Add('## Analysis in full'); $o.Add(''); $o.AddRange([string[]](Get-Content $AnalysisFull -Encoding UTF8)); $o.Add('') }
if ($Priors) { $o.Add('## Rates by area and priority'); $o.Add(''); $o.AddRange([string[]](Get-Content $Priors -Encoding UTF8)); $o.Add('') }
$o.Add('## Disagreements')
$o.Add('')
if ($disagree.Count -eq 0) { $o.Add('None so far.'); $o.Add('') }
foreach ($n in $disagree) {
    $o.Add("### $n")
    $o.Add('')
    $o.Add("- Qwen: $($qb[$n].VERDICT). $($qb[$n].REASON)")
    $o.Add("- Floyd: $($floyd[$n].VERDICT). $($floyd[$n].REASON)")
    $o.Add("- Fix: $(if ($floyd[$n].FIXED) { $floyd[$n].FIXED } else { 'none' })")
    $o.Add('')
}
$onlyFloyd = @(@($floyd.Keys) | Where-Object { -not $qb.Contains($_) } | Sort-Object { Get-Number $_ })
$o.Add('## Checked by Floyd only (Qwen not yet)')
$o.Add('')
$o.Add($(if ($onlyFloyd.Count) { $onlyFloyd -join ', ' } else { 'none' }))
$o.Add('')
$onlyQwen = @(@($qb.Keys) | Where-Object { -not $floyd.Contains($_) } | Sort-Object { Get-Number $_ })
$o.Add('## Checked by Qwen only (Floyd not yet)')
$o.Add('')
$o.Add($(if ($onlyQwen.Count) { $onlyQwen -join ', ' } else { 'none' }))

Set-Content -Path $Out -Value $o -Encoding UTF8
