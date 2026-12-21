<#
.SYNOPSIS
  Reports to MarsTown when one of this project's agents starts or stops. Added by MarsTown; it holds no machine path.

.DESCRIPTION
  Claude Code runs it from the SubagentStart and SubagentStop hooks in .claude/settings.local.json, with the hook's
  JSON on standard input. It reports only for an agent that has a definition file .claude/agents/<name>.md in this
  project, through .marstown/tools/marstown.ps1, from the folder the agent works in (the hook's cwd), so the report
  reaches that folder's own colony store. It never blocks the agent: it always exits 0 and writes nothing to
  standard output. Without MarsTown on the machine the report tool fails and nothing happens.

.EXAMPLE
  '{"agent_type":"picard","cwd":"C:\\work"}' | powershell -NoProfile -File .marstown/tools/marstown-hook.ps1 started
#>

param([string]$Kind)

$ProgressPreference = 'SilentlyContinue'
try {
    if ($Kind -ne 'started' -and $Kind -ne 'done') { exit 0 }

    $raw = [Console]::In.ReadToEnd()
    if ([string]::IsNullOrWhiteSpace($raw)) { exit 0 }
    $hook = $raw | ConvertFrom-Json
    if ($null -eq $hook -or $hook -is [array]) { exit 0 }

    $name = $hook.agent_type
    if (-not ($name -is [string]) -or $name -notmatch '^[A-Za-z0-9][A-Za-z0-9_-]*$') { exit 0 }

    $project = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
    if (-not (Test-Path -LiteralPath (Join-Path $project ".claude\agents\$name.md") -PathType Leaf)) { exit 0 }

    $shim = Join-Path $PSScriptRoot 'marstown.ps1'
    if (-not (Test-Path -LiteralPath $shim -PathType Leaf)) { exit 0 }

    $folder = $project
    if ($hook.cwd -is [string] -and $hook.cwd -and (Test-Path -LiteralPath $hook.cwd -PathType Container)) { $folder = $hook.cwd }

    $agent = $name.ToLowerInvariant()
    $report = [ordered]@{
        template_version = 2
        actor            = 'agent'
        agent            = $agent
        kind             = $Kind
        message          = "$agent $Kind (reported by the MarsTown hook)"
    } | ConvertTo-Json -Compress

    Push-Location -LiteralPath $folder
    try {
        $report | & powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $shim report *> $null
    }
    finally {
        Pop-Location
    }
}
catch {
}

exit 0
