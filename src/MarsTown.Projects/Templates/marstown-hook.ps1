<#
.SYNOPSIS
  Reports to MarsTown when one of this project's agents starts or stops. Added by MarsTown; it holds no machine path.

.DESCRIPTION
  Claude Code runs it from the SubagentStart and SubagentStop hooks in .claude/settings.local.json, with the hook's
  JSON on standard input. It reports through .marstown/tools/marstown.ps1, from the folder the agent works in (the
  hook's cwd), so the report reaches that folder's own colony store. An agent with a definition file
  .claude/agents/<name>.md in this project reports under its lower-cased name. Any other subagent is an anonymous
  helper (MarsTown spec 017): it reports under its lower-cased name, or under "anonymous" when the name is not a
  plain name, with detail.agent_id when the input has a usable agent_id; the raw name is never sent. It never blocks
  the agent: it always exits 0 and writes nothing to standard output. Without MarsTown on the machine the report tool fails and nothing happens.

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
    if (-not ($name -is [string])) { exit 0 }
    if ($name -cnotmatch '^[A-Za-z0-9][A-Za-z0-9_-]*$') { $name = 'anonymous' }

    $project = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
    $named = Test-Path -LiteralPath (Join-Path $project ".claude\agents\$name.md") -PathType Leaf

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
    }
    $id = $hook.agent_id
    if (-not $named -and $id -is [string] -and $id -cmatch '^[A-Za-z0-9_-]{1,64}$') {
        $report.detail = [ordered]@{ agent_id = $id }
    }
    $report = $report | ConvertTo-Json -Compress

    # The shim runs in this PowerShell (no second process); its console error output is muted like its other streams.
    $stderr = [Console]::Error
    Push-Location -LiteralPath $folder
    try {
        [Console]::SetError([IO.TextWriter]::Null)
        $report | & $shim report *> $null
    }
    finally {
        [Console]::SetError($stderr)
        Pop-Location
    }
}
catch {
}

exit 0
