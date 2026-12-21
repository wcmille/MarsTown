<#
.SYNOPSIS
  Restore (local cache only), build, format check and fast tests, with quiet output.
.DESCRIPTION
  Default: restore, build -warnaserror, dotnet format --verify-no-changes, then tests with
  Category!=Slow at -m:4 and xUnit.MaxParallelThreads=4.
  -Only <name>  one test project (for example Core or MarsTown.Core.Tests); builds and tests only that project and format checks it and
                the product project it tests.
  -Filter       override the test filter of the default run (used by the self-test).
  -SelfTest     check the log parser on a canned log and exit.
  Full logs go to the system temp folder; the screen gets exit codes, one line per project and
  the errors of a failed restore, build or format check, and each failing
  test with its first message line. Exit code 0 only if every step passed.
#>
[CmdletBinding()]
param(
    [string]$Only,
    [string]$Filter = 'Category!=Slow',
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function Get-TestSummary([string[]]$Lines) {
    # Returns @{ Projects = lines "Passed!/Failed! ... - X.dll"; Failures = "name: first message line" }
    $projects = @(); $failures = @()
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        $l = $Lines[$i]
        if ($l -match '^\s*(Passed|Failed)!\s+-\s+Failed:\s*(\d+),\s*Passed:\s*(\d+),\s*Skipped:\s*(\d+),\s*Total:\s*\d+.*-\s+(\S+\.dll)') {
            $projects += [pscustomobject]@{ Name = ($Matches[5] -replace '\.dll$', ''); Result = $Matches[1]; Failed = [int]$Matches[2]; Passed = [int]$Matches[3]; Skipped = [int]$Matches[4] }
        }
        elseif ($l -match '^\s*Failed\s+(\S.*?)\s+\[[^\]]*\]\s*$') {
            $name = $Matches[1]; $msg = ''
            for ($j = $i + 1; $j -lt [Math]::Min($i + 8, $Lines.Count); $j++) {
                if ($Lines[$j] -match '^\s*Error Message:') {
                    for ($k = $j + 1; $k -lt [Math]::Min($j + 4, $Lines.Count); $k++) {
                        if ($Lines[$k].Trim()) { $msg = $Lines[$k].Trim(); break }
                    }
                    break
                }
            }
            $failures += "${name}: $msg"
        }
    }
    return @{ Projects = $projects; Failures = $failures }
}

if ($SelfTest) {
    $canned = @(
        '  Failed Some.Ns.Thing_fails(x: 1) [12 ms]',
        '  Error Message:',
        '   Assert.Equal() Failure: Values differ',
        '   Expected: 1',
        'Failed!  - Failed:     1, Passed:    10, Skipped:     0, Total:    11, Duration: 1 s - MarsTown.Fake.Tests.dll (net10.0)',
        'Passed!  - Failed:     0, Passed:     5, Skipped:     1, Total:     6, Duration: 1 s - MarsTown.Ok.Tests.dll (net10.0)')
    $s = Get-TestSummary $canned
    $ok = ($s.Projects.Count -eq 2) -and ($s.Projects[0].Result -eq 'Failed') -and ($s.Projects[0].Failed -eq 1) -and
          ($s.Projects[1].Passed -eq 5) -and ($s.Failures.Count -eq 1) -and ($s.Failures[0] -eq 'Some.Ns.Thing_fails(x: 1): Assert.Equal() Failure: Values differ')
    if ($ok) { Write-Output 'self-test: ok'; exit 0 } else { Write-Output 'self-test: FAILED'; $s | Out-String | Write-Output; exit 1 }
}

$logDir = Join-Path ([IO.Path]::GetTempPath()) 'marstown-check'
New-Item -ItemType Directory -Force $logDir | Out-Null
# The process id keeps two checks that start in the same second apart.
$stamp = "$(Get-Date -Format 'yyyyMMdd-HHmmss')-$PID"
# Without this every build leaves idle MSBuild nodes behind, about 150 MB each.
$env:MSBUILDDISABLENODEREUSE = '1'
$script:worst = 0

function Invoke-Step([string]$Label, [string]$ArgString) {
    $log = Join-Path $logDir "$stamp-$($Label -replace '[^A-Za-z0-9]+', '-').log"
    # cmd redirects to the log, so waiting ends with dotnet itself, not with MSBuild nodes it leaves behind.
    $psi = New-Object Diagnostics.ProcessStartInfo
    $psi.FileName = $env:ComSpec
    $psi.Arguments = "/c `"dotnet $ArgString > `"`"$log`"`" 2>&1`""
    $psi.WorkingDirectory = $root
    $psi.UseShellExecute = $false
    $p = [Diagnostics.Process]::Start($psi)
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { $script:worst = 1 }
    Write-Host ("{0}: exit {1}  (log {2})" -f $Label, $p.ExitCode, $log)
    return [pscustomobject]@{ Exit = $p.ExitCode; Log = $log }
}

# The errors go to the screen too: a local model may not read the log, which lies outside its folder.
function Show-Errors($r) {
    if ($r.Exit -eq 0) { return }
    Get-Content $r.Log | Where-Object { $_ -match '\berror\b' } |
        ForEach-Object { ($_ -replace '\s*\[[^\]]*proj\]\s*$', '').Replace("$root\", '').Trim() } |
        Select-Object -Unique -First 10 | ForEach-Object { Write-Host "    $_" }
}

function Show-Tests($r, [string]$Label) {
    $s = Get-TestSummary (Get-Content $r.Log)
    $ok = @($s.Projects | Where-Object { $_.Result -eq 'Passed' })
    foreach ($p in $s.Projects | Where-Object { $_.Result -ne 'Passed' }) {
        Write-Host ("  FAILED {0}  failed {1}, passed {2}, skipped {3}" -f $p.Name, $p.Failed, $p.Passed, $p.Skipped)
    }
    if ($ok.Count) { Write-Host ("  {0} project(s) passed, {1} tests" -f $ok.Count, ($ok | Measure-Object Passed -Sum).Sum) }
    foreach ($f in $s.Failures) { Write-Host "  FAILING $f" }
    if ($r.Exit -ne 0 -and $s.Projects.Count -eq 0) {
        Write-Host "  no test results parsed; first error lines:"
        Get-Content $r.Log | Where-Object { $_ -match 'error|MSB\d+' } | Select-Object -First 5 | ForEach-Object { Write-Host "    $_" }
    }
    return $s
}

# Target: the solution, or one project.
$sln = Get-ChildItem -Path $root -Filter *.sln | Select-Object -First 1
if (-not $sln) { Write-Output 'check: no solution yet; nothing to build or test.'; Write-Output 'check: ok'; exit 0 }
$prefix = [IO.Path]::GetFileNameWithoutExtension($sln.Name)
$target = $sln.FullName
$formatTargets = @($target)
if ($Only) {
    $name = if ($Only -like "$prefix.*") { $Only } else { "$prefix.$Only.Tests" }
    $found = Get-ChildItem (Join-Path $root 'tests') -Recurse -Filter "$name.csproj" | Select-Object -First 1
    if (-not $found) { Write-Output "check: no test project named $name under tests"; exit 2 }
    $target = $found.FullName
    $formatTargets = @($target)
    $product = $name -replace '\.Tests$', ''
    $productFile = Join-Path $root "src\$product\$product.csproj"
    if (Test-Path $productFile) { $formatTargets += $productFile }
}

$cache = Join-Path $env:USERPROFILE '.nuget\packages'
Show-Errors (Invoke-Step 'restore' "restore `"$target`" --source `"$cache`" --nologo -v q")
if ($script:worst) { Write-Output 'check: restore from the local cache failed; a download needs the developer''s approval.'; exit 1 }
Show-Errors (Invoke-Step 'build' "build `"$target`" --no-restore -warnaserror --nologo -v q")
if ($script:worst) { exit 1 }
foreach ($f in $formatTargets) {
    $label = if ($Only) { "format $([IO.Path]::GetFileNameWithoutExtension($f))" } else { 'format' }
    Show-Errors (Invoke-Step $label "format `"$f`" --verify-no-changes --no-restore -v q")
}

function Invoke-Tests([string]$Label, [string]$FilterText, [int]$Threads) {
    $common = "--no-build --filter `"$FilterText`" --nologo -v q --logger `"console;verbosity=minimal`""
    $tail = "-m:$Threads -- xUnit.MaxParallelThreads=$Threads"
    if ($Only) {
        $r = Invoke-Step $Label "test `"$target`" $common $tail"
        $null = Show-Tests $r $Label
        return
    }
    $before = $script:worst
    $r = Invoke-Step $Label "test `"$target`" $common $tail"
    $s = Show-Tests $r $Label
    if ($r.Exit -ne 0 -and $s.Projects.Count -eq 0) {
        # The solution call gave no per-project results; retry one project per call.
        Write-Host "  retrying one project per call"
        $script:worst = $before
        foreach ($proj in Get-ChildItem (Join-Path $root 'tests') -Recurse -Filter '*.Tests.csproj') {
            $pr = Invoke-Step "$Label $($proj.BaseName)" "test `"$($proj.FullName)`" $common $tail"
            $null = Show-Tests $pr $Label
        }
    }
}

Invoke-Tests 'tests' $Filter 4
Write-Output ("check: {0}" -f $(if ($script:worst) { 'FAILED' } else { 'ok' }))
exit $script:worst
