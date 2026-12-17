<#
.SYNOPSIS
  The marstown command for this project's agents. Added by MarsTown; it holds no machine path.

.DESCRIPTION
  Reads only `cli` from %LOCALAPPDATA%\MarsTown\settings.json (MarsTown writes it) and runs that command line tool
  with the same arguments, standard input and current folder. The tool finds this project's colony store from the
  current folder, so a report always goes to the project the agent works in. With no usable `cli` it exits 2.

.EXAMPLE
  $report | powershell -NoProfile -File .marstown/tools/marstown.ps1 report
#>

$ErrorActionPreference = 'Stop'

$cli = $null
try {
    if ($env:LOCALAPPDATA) {
        $settings = Join-Path $env:LOCALAPPDATA 'MarsTown\settings.json'
        if ((Test-Path -LiteralPath $settings -PathType Leaf) -and (Get-Item -LiteralPath $settings).Length -le 65536) {
            $cli = (Get-Content -LiteralPath $settings -Raw -Encoding UTF8 | ConvertFrom-Json).cli
        }
    }
}
catch {
    $cli = $null
}

if (-not ($cli -is [string]) -or -not $cli -or -not (Test-Path -LiteralPath $cli -PathType Leaf)) {
    [Console]::Error.WriteLine('MarsTown is not installed on this machine: start MarsTown once')
    exit 2
}

$OutputEncoding = New-Object System.Text.UTF8Encoding $false
$lines = @($input)
if ($lines.Count -gt 0) {
    ($lines -join "`n") | & dotnet $cli @args
}
else {
    & dotnet $cli @args
}

exit $LASTEXITCODE
