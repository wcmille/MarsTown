<#
.SYNOPSIS
  Keeps the index of the local model's bug reports: one row each, with its status.
.DESCRIPTION
  qwen-triage.ps1 reads the docs/Qwen_Findings*.md files (or -ReportPath), which only qwen-hunt.ps1 writes, and adds a row to
  docs/Qwen_Triage.md for each report that has none. Rows already there are kept as written, so
  Status, Commit and Note are edited by hand (Picard only). Priority: 1 processing, files and data;
  2 catalog and projects; 3 screens and labels. Report lines in a dated file are written date:first-last. Gist is the report's SUMMARY line, else the start of its ACTUAL line.
#>
param(
    [string]$ReportPath,
    [string]$IndexPath
)
$ErrorActionPreference = 'Stop'
# Not defaults of the parameters: with powershell -File, Windows PowerShell has no $PSScriptRoot there.
$reports = if ($ReportPath) { @($ReportPath) } else {
    @(Get-ChildItem (Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\Qwen_Findings*.md') | Sort-Object Name | ForEach-Object { $_.FullName })
}
if (-not $IndexPath) { $IndexPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\Qwen_Triage.md' }
$utf8 = New-Object Text.UTF8Encoding $false

function Get-Priority([string]$File) {
    if ($File -match '/Catalog/|^src/Starcross\.App\.Core/Projects/') { return 2 }
    if ($File -match '^src/Starcross\.App(\.Core)?/') { return 3 }
    1
}

function Format-Cell([string]$Text, [int]$Length) {
    $text = $Text.Trim()
    if ($text.Length -gt $Length) { $text = $text.Substring(0, $Length - 3) + '...' }
    $text.Replace('|', '\|')
}

$known = @{}
$rows = @()
if (Test-Path $IndexPath) {
    foreach ($line in [IO.File]::ReadAllLines($IndexPath, $utf8)) {
        if ($line -match '^\| (\d+) \|') { $known[[int]$Matches[1]] = $true; $rows += $line }
    }
}

# The hunt may be appending, so only a report whose block is closed is taken.
foreach ($report in $reports) {
    $day = if ($report -match '_(\d{4}-\d\d-\d\d)\.md$') { "$($Matches[1]):" } else { '' }
    $lines = [IO.File]::ReadAllLines($report, $utf8)
    $file = ''
    $number = 0
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^## (\S+)') { $file = $Matches[1] }
        elseif ($lines[$i] -match '^### Q-(\d+)') { $number = [int]$Matches[1]; $first = $i + 1; $method = ''; $gist = ''; $summary = '' }
        elseif (-not $number) { continue }
        elseif ($lines[$i] -match '^SUMMARY:(.*)') { $summary = $Matches[1] }
        elseif ($lines[$i] -match '^METHOD:(.*)') { $method = $Matches[1] }
        elseif ($lines[$i] -match '^ACTUAL:(.*)') { $gist = $Matches[1] }
        elseif ($lines[$i] -eq '```') {
            if (-not $known[$number]) {
                $rows += '| {0} | {1} | {2} | {3} | {4} | {7}{5}-{6} | unchecked | | |' -f $number, (Get-Priority $file), $file,
                    (Format-Cell $method 60), (Format-Cell $(if ($summary) { $summary } else { $gist }) 100), $first, ($i + 1), $day
            }
            $number = 0
        }
    }
}

$header = @(
    '# Qwen triage', '',
    'Index of docs/Qwen_Findings*.md (tools/qwen-triage.ps1). Only Picard writes here.',
    'Status: unchecked, with Floyd, fixed, false, duplicate or parked.', '',
    '| Q | Pri | Source file | Method | Gist | Report lines | Status | Commit | Note |',
    '|---|---|---|---|---|---|---|---|---|')
[IO.File]::WriteAllLines($IndexPath, [string[]]($header + $rows), $utf8)
Write-Host "qwen-triage: $($rows.Count) reports in $IndexPath"
