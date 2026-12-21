<#
.SYNOPSIS
  Harness-agnostic preflight and optional live round-trip check for Ollama + local models.
.DESCRIPTION
  local-agent-selftest.ps1 -RepoRoot <project repository> -Model <ollama model> [-GpuLock <file>] [-Live]
  By default, runs a zero-VRAM preflight check: verifies claude.exe is resolvable, the GPU lock file (-GpuLock, default dev_tools\.gpu.lock
  of the project, relative to each of its git worktrees) is not held, Ollama responds, and the requested model is installed locally.
  With -Live (uses VRAM), sends "What is the capital of France? Reply with one word." to the model
  via Ollama's Anthropic-compatible endpoint and checks that the reply contains "Paris".
#>
param(
    [Parameter(Mandatory = $true)][string]$Model,
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string]$OllamaPath = (Join-Path $env:LOCALAPPDATA 'Programs\Ollama\ollama.exe'),
    [string]$ClaudePath = '',
    [string]$GpuLock = 'dev_tools\.gpu.lock',
    [switch]$Live
)
$ErrorActionPreference = 'Stop'

if (-not $ClaudePath) {
    if (Get-Command 'claude' -ErrorAction SilentlyContinue) {
        $ClaudePath = 'claude'
    } else {
        $found = Get-Item (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages\Anthropic.ClaudeCode_*\claude.exe') -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($found) { $ClaudePath = $found.FullName }
    }
    if (-not $ClaudePath) { throw 'local-agent-selftest: could not find claude (not on PATH or in WinGet Packages).' }
}

$trees = @(git -C $RepoRoot worktree list --porcelain | Where-Object { $_ -like 'worktree *' } | ForEach-Object { $_.Substring(9) })
if (@($trees | Where-Object { $GpuLock -and (Test-Path (Join-Path $_ $GpuLock)) }).Count -gt 0) {
    throw "local-agent-selftest: GPU tests are running ($GpuLock is held)."
}

$installed = @(& $OllamaPath list | ForEach-Object { ($_ -split '\s+')[0] })
if ($LASTEXITCODE -ne 0) { throw 'local-agent-selftest: could not query Ollama (is Ollama running?).' }
$full = if (($Model -split '/')[-1] -match ':') { $Model } else { "${Model}:latest" }
if ($installed -notcontains $full) { throw "local-agent-selftest: $Model is not installed in Ollama. See `ollama list`." }

$reply = $null
if ($Live) {
    $saved = @{}
    Get-ChildItem env: | Where-Object { $_.Name -match '^(ANTHROPIC|CLAUDE)' } | ForEach-Object { $saved[$_.Name] = $_.Value }
    try {
        $saved.Keys | ForEach-Object { Remove-Item "env:$_" -ErrorAction SilentlyContinue }
        $env:ANTHROPIC_BASE_URL = 'http://localhost:11434'
        $env:ANTHROPIC_AUTH_TOKEN = 'ollama'
        $env:ANTHROPIC_API_KEY = 'ollama'
        $ErrorActionPreference = 'Continue'
        $lines = @('What is the capital of France? Reply with one word.' | & $ClaudePath -p --model $Model --output-format stream-json --verbose --tools 'Read')
        $exit = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        $last = $lines | Where-Object { $_ -like '*"type":"result"*' } | Select-Object -Last 1
        if (-not $last) { throw "local-agent-selftest: no result from model (exit $exit)." }
        $parsed = $last | ConvertFrom-Json
        if ($parsed.is_error) { throw "local-agent-selftest: model returned error: $($parsed.result)" }
        $reply = "$($parsed.result)"
        if ($reply -notmatch '\bParis\b') { throw "local-agent-selftest: expected Paris in reply, got: $reply" }
    } finally {
        Get-ChildItem env: | Where-Object { $_.Name -match '^(ANTHROPIC|CLAUDE)' } | ForEach-Object { Remove-Item "env:$($_.Name)" -ErrorAction SilentlyContinue }
        $saved.Keys | ForEach-Object { Set-Item "env:$_" $saved[$_] }
    }
}

[pscustomobject]@{
    Ok    = $true
    Live  = [bool]$Live
    Model = $Model
    Reply = $reply
}

