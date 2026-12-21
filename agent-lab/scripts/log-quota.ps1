<#
.SYNOPSIS
  Appends one row to <DataRoot>\quota.csv: timestamp, hourly (5-hour) quota used, weekly quota used, context size, comments.

.DESCRIPTION
  A script cannot read the plan limits itself: they come from the session's get_usage tool. Whoever reads them
  (Picard, at each quota check) passes the figures here.
  Columns: timestamp (ISO 8601 with offset), hourly_quota_percent, weekly_quota_percent, context_tokens, comments.
  The comment says what was measured (for example 'before Wright survey'). It is quoted when it holds a comma or a quote,
  and a line break in it becomes a space. A file written before the comments column existed is upgraded in place.
  Numbers are written with the invariant culture. The default file is <DataRoot>\quota.csv; -DataRoot defaults to
  <agent-lab>\data\<leaf name of -RepoRoot, lower case>. -Path names the file directly.

.EXAMPLE
  powershell -NoProfile -File agent-lab/scripts/log-quota.ps1 -RepoRoot C:\GitProjects\Starcross -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 151177
#>
param(
    [Parameter(Mandatory)][double]$FiveHourPercent,
    [Parameter(Mandatory)][double]$WeeklyPercent,
    [Parameter(Mandatory)][long]$ContextTokens,
    [string]$Path,
    [string]$RepoRoot,
    [string]$DataRoot,
    [datetimeoffset]$Now = [datetimeoffset]::Now,
    [string]$Comment = '',
    [switch]$ShowPath
)

$ErrorActionPreference = 'Stop'

if (-not $Path) {
    . (Join-Path $PSScriptRoot 'lab-paths.ps1')
    $Path = Join-Path (Resolve-DataRoot -RepoRoot $RepoRoot -DataRoot $DataRoot -LabRoot (Split-Path -Parent $PSScriptRoot)) 'quota.csv'
}

if ($ShowPath) {
    $Path
    return
}

$directory = Split-Path $Path -Parent
if ($directory -and -not (Test-Path $directory)) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}

$inv = [Globalization.CultureInfo]::InvariantCulture
$header = 'timestamp,hourly_quota_percent,weekly_quota_percent,context_tokens,comments'

$text = ($Comment -replace '\s*[\r\n]+\s*', ' ').Trim()
if ($text -match '[,"]') { $text = '"' + $text.Replace('"', '""') + '"' }
$row = '{0},{1},{2},{3},{4}' -f $Now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", $inv), $FiveHourPercent.ToString($inv), $WeeklyPercent.ToString($inv), $ContextTokens.ToString($inv), $text

$exists = (Test-Path $Path) -and (Get-Item $Path).Length -gt 0
if ($exists) {
    $existing = @(Get-Content $Path)
    if ($existing[0] -ne $header) {
        # An older file without the comments column: add the column to the header and an empty field to each row.
        $upgraded = @($header) + @($existing | Select-Object -Skip 1 | ForEach-Object { $_ + ',' })
        Set-Content -Path $Path -Value $upgraded -Encoding ASCII
    }
    Add-Content -Path $Path -Value $row -Encoding ASCII
}
else {
    Add-Content -Path $Path -Value @($header, $row) -Encoding ASCII
}
