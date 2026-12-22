<#
.SYNOPSIS
  Appends one row to dev_tools/quota.csv: timestamp, hourly (5-hour) quota used, weekly quota used, context size, comments.

.DESCRIPTION
  A script cannot read the plan limits itself: they come from the session's get_usage tool. Whoever reads them
  (Picard, at each quota check) passes the figures here.
  Columns: timestamp (ISO 8601 with offset), hourly_quota_percent, weekly_quota_percent, context_tokens, comments.
  The comment says what was measured (for example 'before Wright survey'). It is quoted when it holds a comma or a quote,
  and a line break in it becomes a space. A file written before the comments column existed is upgraded in place.
  If the file is locked (Excel holds it exclusively), the script retries a few times, then appends the row to quota.pending.csv beside it, warns once (Write-Warning) and exits 0; the next successful write moves the pending rows in, in time order, before the new row.
  Numbers are written with the invariant culture. The default file is dev_tools/quota.csv in the main checkout
  (dev_tools is git-ignored, so a worktree writes to the parent checkout's copy).

.EXAMPLE
  powershell -NoProfile -File .marstown/tools/log-quota.ps1 -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 151177
#>
param(
    [Parameter(Mandatory)][double]$FiveHourPercent,
    [Parameter(Mandatory)][double]$WeeklyPercent,
    [Parameter(Mandatory)][long]$ContextTokens,
    [string]$Path,
    [datetimeoffset]$Now = [datetimeoffset]::Now,
    [string]$Comment = '',
    [switch]$ShowPath,
    [int]$RetryCount = 4,
    [int]$RetryDelayMilliseconds = 1000
)

$ErrorActionPreference = 'Stop'

if (-not $Path) {
    $common = (& git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir).Trim()
    $mainCheckout = Split-Path $common -Parent
    $Path = Join-Path $mainCheckout 'dev_tools/quota.csv'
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

$pendingName = 'quota.pending.csv'
$pendingPath = if ($directory) { Join-Path $directory $pendingName } else { $pendingName }

# Rows parked while the main file was locked, oldest first. Timestamp is the first field, which never holds a comma.
function Get-PendingRows {
    if (-not (Test-Path $pendingPath)) { return @() }
    $rows = @(Get-Content $pendingPath | Where-Object { $_ -and $_ -ne $header })
    @($rows | Sort-Object { [datetimeoffset]::Parse(($_ -split ',', 2)[0], $inv) })
}

function Write-MainFile {
    $pendingRows = @(Get-PendingRows)
    $newRows = $pendingRows + @($row)
    $exists = (Test-Path $Path) -and (Get-Item $Path).Length -gt 0
    if ($exists) {
        $existing = @(Get-Content $Path)
        if ($existing[0] -ne $header) {
            # An older file without the comments column: add the column to the header and an empty field to each row.
            $upgraded = @($header) + @($existing | Select-Object -Skip 1 | ForEach-Object { $_ + ',' })
            Set-Content -Path $Path -Value $upgraded -Encoding ASCII
        }
        Add-Content -Path $Path -Value $newRows -Encoding ASCII
    }
    else {
        Add-Content -Path $Path -Value (@($header) + $newRows) -Encoding ASCII
    }
    if ($pendingRows.Count -gt 0) { Remove-Item $pendingPath -Force }
}

# Excel holds quota.csv with an exclusive lock while it is open: retry briefly, then park the row beside the file.
for ($attempt = 1; ; $attempt++) {
    try { Write-MainFile; break }
    catch [System.IO.IOException] {
        if ($attempt -ge $RetryCount) {
            if (-not (Test-Path $pendingPath)) { Add-Content -Path $pendingPath -Value $header -Encoding ASCII }
            Add-Content -Path $pendingPath -Value $row -Encoding ASCII
            Write-Warning "quota.csv is locked (open in Excel?); row saved to $pendingPath and will move into quota.csv on the next successful write."
            break
        }
        Start-Sleep -Milliseconds $RetryDelayMilliseconds
    }
}
