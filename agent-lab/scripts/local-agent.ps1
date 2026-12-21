<#
.SYNOPSIS
  Run one coding task with a local model: Claude Code in its own worktree, pointed at Ollama.
.DESCRIPTION
  local-agent.ps1 -RepoRoot <project repository> -Task <text> -Model <ollama model> -Harness <claude|gemini> [-CheckScript <path>] [-Test <test project>...] [-Base <commit>] [-TimeLimitMinutes <n>] [-SkipCheck]
  Makes a worktree and a branch local-agent/<time> from -Base, runs claude there against the local model, and returns
  what it said, what changed, whether the checks pass afterwards, how many tool calls were refused and where the log is. It commits nothing: whoever called it reviews and commits. -SkipCheck leaves the checks afterwards to the caller.
  The model may read and edit files and run only `<CheckScript> -Only <test project>` for the projects named, which
  leaves GPU tests out. Expects of the project: a git repository with CLAUDE.md or GEMINI.md, and a check script at -CheckScript
  (default tools/check.ps1, relative to the repository) that takes -Only <test project> and leaves GPU tests out. A run past the time limit is stopped, with what it started, and comes back as TimedOut.
  Any model already in Ollama will do (`ollama list`); one that is not there is refused, never downloaded. It can take
  most of the video memory, so run it apart from GPU work.
#>
param(
    [Parameter(Mandatory = $true)][string]$Task,
    [string[]]$Test = @(),
    [string]$Base = 'HEAD',
    [Parameter(Mandatory = $true)][string]$Model,
    [Parameter(Mandatory = $true)][ValidateSet('claude', 'gemini')][string]$Harness,
    [int]$Context = 65536,
    [double]$TimeLimitMinutes = 15,
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string]$ClaudePath = '',
    [string]$CheckScript = 'tools/check.ps1',
    [string]$LogFolder = (Join-Path ([IO.Path]::GetTempPath()) 'agent-lab-local-agent'),
    [string]$OllamaPath = (Join-Path $env:LOCALAPPDATA 'Programs\Ollama\ollama.exe'),
    [switch]$SkipModelSetup,
    # For a caller that runs the checks itself (qwen-pipeline.ps1 -FindAndTest): Check comes back empty.
    [switch]$SkipCheck
)
$ErrorActionPreference = 'Stop'

# Only a plain project name, so that nothing such as -Push can ride along into an allowed command.
foreach ($name in $Test) {
    if ($name -notmatch '^[A-Za-z][A-Za-z.]*$') { throw "local-agent: '$name' is not a test project name." }
}

if (-not $ClaudePath) {
    if (Get-Command 'claude' -ErrorAction SilentlyContinue) {
        $ClaudePath = 'claude'
    } else {
        $found = Get-Item (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages\Anthropic.ClaudeCode_*\claude.exe') -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($found) { $ClaudePath = $found.FullName }
    }
    if (-not $ClaudePath) { throw 'local-agent: could not find claude (not on PATH or in WinGet Packages).' }
}

# Ollama's own default context can be too small for an agent, so ask for a copy of the model that sets it.
$run = $Model
if (-not $SkipModelSetup) {
    $run = ($Model -replace '[:/]', '-') + "-ctx$Context"
    $installed = @(& $OllamaPath list | ForEach-Object { ($_ -split '\s+')[0] })
    # `ollama create` fetches a base model it does not have, so look first: downloads are the developer's to approve.
    $full = if (($Model -split '/')[-1] -match ':') { $Model } else { "${Model}:latest" }
    if ($installed -notcontains $full) { throw "local-agent: $Model is not installed in Ollama. See `ollama list`." }
    if ($installed -notcontains "${run}:latest") {
        $file = Join-Path ([IO.Path]::GetTempPath()) "$run.Modelfile"
        Set-Content $file "FROM $Model`nPARAMETER num_ctx $Context" -Encoding ascii
        $ErrorActionPreference = 'Continue'
        & $OllamaPath create $run -f $file 2>$null | Out-Null
        $ErrorActionPreference = 'Stop'
        if ($LASTEXITCODE -ne 0) { throw "local-agent: could not prepare $run (is Ollama running?)" }
    }
}

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$branch = "local-agent/$stamp"
$ErrorActionPreference = 'Continue'
# Outside the repository: under it, Claude Code also loads the CLAUDE.md of the folders above, and the model then
# reaches for files there.
$worktree = Join-Path $LogFolder "worktrees\local-$stamp"
git -C $RepoRoot worktree add -q -b $branch $worktree $Base 2>$null
$ErrorActionPreference = 'Stop'
if ($LASTEXITCODE -ne 0) { throw "local-agent: could not make a worktree from $Base." }

New-Item -ItemType Directory -Path $LogFolder -Force | Out-Null
$log = Join-Path $LogFolder "$stamp.jsonl"

# The check script writes its full logs to the temp folder, which the model could not read. One folder for each run,
# so that it reads its own logs and no earlier run's.
$temp = Join-Path ([IO.Path]::GetTempPath()) "local-agent-$stamp"
New-Item -ItemType Directory -Path $temp -Force | Out-Null

$commands = @($Test | ForEach-Object { "powershell -NoProfile -File $CheckScript -Only $_" })
$instructionsFile = if ($Harness -eq 'gemini') { 'GEMINI.md' } else { 'CLAUDE.md' }
$rules = "You work on a project on Windows. Follow $instructionsFile in this folder. Write a failing test first, then the fix. " +
    'Do not run or write tests that use the GPU. You cannot commit: leave your changes in the files. git is not available: do not try it. ' +
    'Use paths relative to your current folder, with forward slashes, and the Read, Glob and Grep tools to look around. '
$rules += if ($commands) { 'The only commands you may run, typed exactly: ' + ($commands -join ' ; ') } else { 'You cannot run commands.' }

$arguments = @('-p', '--model', $run, '--setting-sources', 'project', '--strict-mcp-config', '--permission-mode', 'acceptEdits',
    '--output-format', 'stream-json', '--verbose', '--append-system-prompt', $rules, '--add-dir', $temp,
    '--tools', 'Read,Edit,Write,Glob,Grep,Bash', '--disallowedTools', 'Bash(git *)')
if ($commands) { $arguments += '--allowedTools'; $arguments += @($commands | ForEach-Object { "Bash($_)" }) }

# The child gets no Anthropic or Claude variable of the caller's: no key or account of theirs goes to the local server.
$saved = @{}
Get-ChildItem env: | Where-Object { $_.Name -match '^(ANTHROPIC|CLAUDE)' } | ForEach-Object { $saved[$_.Name] = $_.Value }
$timeout = $env:BASH_DEFAULT_TIMEOUT_MS
$oldTemp = $env:TEMP, $env:TMP
$clock = [Diagnostics.Stopwatch]::StartNew()
try {
    $saved.Keys | ForEach-Object { Remove-Item "env:$_" -ErrorAction SilentlyContinue }
    $env:ANTHROPIC_BASE_URL = 'http://localhost:11434'
    $env:ANTHROPIC_AUTH_TOKEN = 'ollama'
    $env:ANTHROPIC_API_KEY = 'ollama'
    $env:CLAUDE_CONFIG_DIR = Join-Path $LogFolder "config-$Harness"
    # A cd in one command would otherwise move where the model's next relative path lands.
    $env:CLAUDE_BASH_MAINTAIN_PROJECT_WORKING_DIR = '1'
    # A build left in the background is waited for with guessed sleeps. In the foreground, the command returns when it ends.
    $env:CLAUDE_CODE_DISABLE_BACKGROUND_TASKS = '1'
    $env:TEMP = $env:TMP = $temp
    $env:BASH_DEFAULT_TIMEOUT_MS = '600000'
    Push-Location $worktree
    try {
        $ErrorActionPreference = 'Continue'
        $OutputEncoding = New-Object Text.UTF8Encoding $false
        # The model can repeat itself without end. A second thread stops what this run started once the time is up,
        # while this one is blocked on it.
        $watch = [powershell]::Create().AddScript({
                param($parent, $since, $seconds)
                Start-Sleep -Seconds $seconds
                $late = Get-CimInstance Win32_Process -Filter "ParentProcessId=$parent" |
                    Where-Object { $_.CreationDate -ge $since }
                foreach ($process in $late) { & taskkill.exe /T /F /PID $process.ProcessId | Out-Null }
            }).AddArgument($PID).AddArgument((Get-Date)).AddArgument([int][math]::Ceiling($TimeLimitMinutes * 60))
        $alarm = $watch.BeginInvoke()
        $Task | & $ClaudePath @arguments | Out-File $log -Encoding utf8
        $exit = $LASTEXITCODE
        $timedOut = $clock.Elapsed.TotalMinutes -ge $TimeLimitMinutes
        if ($timedOut) { $watch.EndInvoke($alarm) | Out-Null } else { $watch.Stop() }
        $watch.Dispose()
    } finally { Pop-Location; $ErrorActionPreference = 'Stop' }
} finally {
    Get-ChildItem env: | Where-Object { $_.Name -match '^(ANTHROPIC|CLAUDE)' } | ForEach-Object { Remove-Item "env:$($_.Name)" -ErrorAction SilentlyContinue }
    $saved.Keys | ForEach-Object { Set-Item "env:$_" $saved[$_] }
    $env:BASH_DEFAULT_TIMEOUT_MS = $timeout
    $env:TEMP, $env:TMP = $oldTemp
}

# The model's word on the outcome is not evidence, so the checks are run again here.
$changed = @(git -C $worktree status --porcelain)
$checks = @()
if ($changed -and -not $SkipCheck) {
    Push-Location $worktree
    try {
        $ErrorActionPreference = 'Continue'
        foreach ($name in $Test) {
            & powershell -NoProfile -File $CheckScript -Only $name | Out-File "$log.$name.check.txt" -Encoding utf8
            $checks += "${name}: " + $(if ($LASTEXITCODE -eq 0) { 'passed' } else { 'FAILED' })
        }
    } finally { Pop-Location; $ErrorActionPreference = 'Stop' }
}

$last = Get-Content $log | Where-Object { $_ -like '*"type":"result"*' } | Select-Object -Last 1
$result = if ($last) { $last | ConvertFrom-Json } else { $null }
[pscustomobject]@{
    Result   = if ($timedOut) { "stopped after the time limit of $TimeLimitMinutes minutes" } elseif ($result) { $result.result } else { "no result (claude exit $exit)" }
    Failed   = $timedOut -or (-not $result) -or [bool]$result.is_error
    TimedOut = $timedOut
    Changed  = $changed
    Check    = $checks
    Refused  = @($result.permission_denials | Where-Object { $_ }).Count
    Branch   = $branch
    Worktree = $worktree
    Log      = $log
    Minutes  = [math]::Round($clock.Elapsed.TotalMinutes, 1)
    Model    = $Model
    Harness  = $Harness
}

