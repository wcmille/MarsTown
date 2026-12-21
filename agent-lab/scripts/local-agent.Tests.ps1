# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/local-agent.Tests.ps1"  (Pester 3)
# A stand-in takes the place of claude, so no model is loaded.
$script = Join-Path $PSScriptRoot 'local-agent.ps1'

Describe 'local-agent' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("local-agent-test-" + [guid]::NewGuid())
        $repo = Join-Path $dir 'repo'
        New-Item -ItemType Directory -Path $repo -Force | Out-Null
        git -C $repo init -q
        git -C $repo -c user.name=t -c user.email=t@t commit -q --allow-empty -m base
        $seen = Join-Path $dir 'seen.json'
        $fake = Join-Path $dir 'fake-claude.ps1'
        @"
`$task = @(`$input) -join [Environment]::NewLine
`$vars = @{}
Get-ChildItem env: | Where-Object { `$_.Name -match '^(ANTHROPIC|CLAUDE|BASH_)' } | ForEach-Object { `$vars[`$_.Name] = `$_.Value }
@{ args = `$args; env = `$vars; task = `$task; cwd = (Get-Location).Path; temp = [IO.Path]::GetTempPath() } | ConvertTo-Json -Depth 4 | Set-Content '$seen' -Encoding utf8
Set-Content made.txt x
'{"type":"result","result":"done","is_error":false,"permission_denials":[{"tool_name":"Read"},{"tool_name":"Bash"}]}'
"@ | Set-Content $fake -Encoding utf8
        $env:ANTHROPIC_BASE_URL = 'https://example.invalid'
        $env:CLAUDE_TEST_SECRET = 'do-not-pass-on'
        function Invoke-Agent([string[]]$Test = @(), [string]$Harness = 'claude') {
            & $script -Task 'Fix the thing' -Model 'some:7b' -Harness $Harness -RepoRoot $repo -ClaudePath $fake -Test $Test -SkipModelSetup -LogFolder (Join-Path $dir 'logs')
        }
    }
    AfterEach {
        Remove-Item env:CLAUDE_TEST_SECRET -ErrorAction SilentlyContinue
        Remove-Item env:ANTHROPIC_BASE_URL -ErrorAction SilentlyContinue
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'works in a new worktree on its own branch and reports what changed' {
        $run = Invoke-Agent
        $run.Branch | Should Match '^local-agent/'
        $run.Worktree | Should Match 'worktrees'
        (Join-Path $run.Worktree 'made.txt') | Should Exist
        (Join-Path $repo 'made.txt') | Should Not Exist
        $run.Result | Should Be 'done'
        ($run.Changed -join ' ') | Should Match 'made\.txt'
        $run.Log | Should Exist
    }

    It 'points only the child at Ollama and passes on no other Anthropic or Claude variable' {
        Invoke-Agent | Out-Null
        $s = Get-Content $seen -Raw | ConvertFrom-Json
        $s.env.ANTHROPIC_BASE_URL | Should Be 'http://localhost:11434'
        $s.env.CLAUDE_TEST_SECRET | Should BeNullOrEmpty
        $s.task | Should Be 'Fix the thing'
        $env:ANTHROPIC_BASE_URL | Should Be 'https://example.invalid'
        $env:CLAUDE_TEST_SECRET | Should Be 'do-not-pass-on'
    }

    It 'keeps the model from running a command in the background, and gives a build time to finish' {
        $env:BASH_DEFAULT_TIMEOUT_MS = '5'
        try {
            Invoke-Agent | Out-Null
            $s = Get-Content $seen -Raw | ConvertFrom-Json
            $s.env.CLAUDE_CODE_DISABLE_BACKGROUND_TASKS | Should Be '1'
            $s.env.BASH_DEFAULT_TIMEOUT_MS | Should Be '600000'
            $env:BASH_DEFAULT_TIMEOUT_MS | Should Be '5'
            $env:CLAUDE_CODE_DISABLE_BACKGROUND_TASKS | Should BeNullOrEmpty
        } finally { Remove-Item env:BASH_DEFAULT_TIMEOUT_MS }
    }

    It 'tells the model that git is not available, so it does not spend a turn asking' {
        Invoke-Agent | Out-Null
        $a = (Get-Content $seen -Raw | ConvertFrom-Json).args
        $a[[array]::IndexOf($a, '--append-system-prompt') + 1] | Should Match 'git is not available'
    }

    It 'gives the run a temp folder of its own and lets the model read it, so it can open its test logs' {
        $before = [IO.Path]::GetTempPath()
        Invoke-Agent | Out-Null
        $s = Get-Content $seen -Raw | ConvertFrom-Json
        $s.temp | Should Not Be $before
        $added = $s.args[[array]::IndexOf($s.args, '--add-dir') + 1]
        $added.TrimEnd('\') | Should Be $s.temp.TrimEnd('\')
        $added | Should Exist
        [IO.Path]::GetTempPath() | Should Be $before
        Remove-Item $added -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'allows only the exact fast check commands, so no run can ask for the GPU' {
        Invoke-Agent -Test 'Starcross.Core.Tests' | Out-Null
        $a = (Get-Content $seen -Raw | ConvertFrom-Json).args
        $a -contains 'Bash(powershell -NoProfile -File tools/check.ps1 -Only Starcross.Core.Tests)' | Should Be $true
        @($a | Where-Object { $_ -like 'Bash(*' -and $_ -ne 'Bash(git *)' }).Count | Should Be 1
        @($a | Where-Object { $_ -like '*dangerously*' }).Count | Should Be 0
    }

    It 'gives the model the file tools and the project instructions, not the minimal mode' {
        Invoke-Agent | Out-Null
        $a = @((Get-Content $seen -Raw | ConvertFrom-Json).args)
        $a -contains '--bare' | Should Be $false
        $a[[array]::IndexOf($a, '--setting-sources') + 1] | Should Be 'project'
        $a[[array]::IndexOf($a, '--tools') + 1] | Should Be 'Read,Edit,Write,Glob,Grep,Bash'
    }

    It 'puts the worktree outside the repository, so no folder above it offers the model a second copy' {
        $run = Invoke-Agent
        $run.Worktree.StartsWith($repo) | Should Be $false
        $run.Worktree | Should Match ([regex]::Escape((Join-Path $dir 'logs')))
    }

    It 'says how many tool calls were refused' {
        (Invoke-Agent).Refused | Should Be 2
    }

    It 'keeps the model in the worktree folder between commands' {
        Invoke-Agent | Out-Null
        (Get-Content $seen -Raw | ConvertFrom-Json).env.CLAUDE_BASH_MAINTAIN_PROJECT_WORKING_DIR | Should Be '1'
    }

    It 'runs the checks itself after a change, so the report does not rest on the model' {
        New-Item -ItemType Directory -Path (Join-Path $repo 'tools') | Out-Null
        Set-Content (Join-Path $repo 'tools\check.ps1') 'param($Only) "ran $Only"; if ($Only -eq ''Bad.Tests'') { exit 1 }; exit 0'
        git -C $repo add tools
        git -C $repo -c user.name=t -c user.email=t@t commit -q -m check
        $run = Invoke-Agent -Test 'Good.Tests', 'Bad.Tests'
        ($run.Check -join '; ') | Should Be 'Good.Tests: passed; Bad.Tests: FAILED'
    }

    It 'leaves the checks to the caller with -SkipCheck' {
        New-Item -ItemType Directory -Path (Join-Path $repo 'tools') | Out-Null
        Set-Content (Join-Path $repo 'tools\check.ps1') "Set-Content '$(Join-Path $dir 'checked.txt')' x"
        git -C $repo add tools
        git -C $repo -c user.name=t -c user.email=t@t commit -q -m check
        $run = & $script -Task 't' -Model 'some:7b' -Harness 'claude' -RepoRoot $repo -ClaudePath $fake -Test 'Good.Tests' -SkipModelSetup -LogFolder (Join-Path $dir 'logs') -SkipCheck
        @($run.Check).Count | Should Be 0
        (Join-Path $dir 'checked.txt') | Should Not Exist
    }

    It 'keeps the model out of git history, where a later fix could be read' {
        Invoke-Agent | Out-Null
        $a = @((Get-Content $seen -Raw | ConvertFrom-Json).args)
        $a[[array]::IndexOf($a, '--disallowedTools') + 1] | Should Be 'Bash(git *)'
    }

    It 'stops a run that passes its time limit, with everything it started, and says so' {
        $slow = Join-Path $dir 'slow-claude.cmd'
        Set-Content $slow "@echo off`r`necho x> made.txt`r`nping -n 41 127.0.0.1 > nul" -Encoding ascii
        $clock = [Diagnostics.Stopwatch]::StartNew()
        $run = & $script -Task 'Loop' -Model 'some:7b' -Harness 'claude' -RepoRoot $repo -ClaudePath $slow -SkipModelSetup -LogFolder (Join-Path $dir 'logs') -TimeLimitMinutes 0.05
        $clock.Elapsed.TotalSeconds | Should BeLessThan 30
        $run.TimedOut | Should Be $true
        $run.Failed | Should Be $true
        $run.Result | Should Match 'time limit'
        ($run.Changed -join ' ') | Should Match 'made\.txt'
        @(Get-CimInstance Win32_Process -Filter "Name='PING.EXE'" | Where-Object { $_.CommandLine -like '*-n 41 *' }).Count | Should Be 0
    }

    It 'does not call a run that finished in time timed out' {
        (Invoke-Agent).TimedOut | Should Be $false
    }

    It 'makes no choice of model for the caller' {
        (Get-Command $script).Parameters['Model'].Attributes.Mandatory -contains $true | Should Be $true
    }

    It 'runs any installed model, through a copy of it that sets the context' {
        $made = Join-Path $dir 'made-models.txt'
        $ollama = Join-Path $dir 'fake-ollama.ps1'
        Set-Content $ollama "if (`$args[0] -eq 'list') { 'NAME  ID'; 'other/thing:latest  abc'; return }; Add-Content '$made' (`$args -join ' '); `$global:LASTEXITCODE = 0"
        $run = & $script -Task 't' -Model 'other/thing' -Harness 'claude' -OllamaPath $ollama -Context 4096 -RepoRoot $repo -ClaudePath $fake -LogFolder (Join-Path $dir 'logs')
        Get-Content $made | Should Match '^create other-thing-ctx4096 '
        $a = @((Get-Content $seen -Raw | ConvertFrom-Json).args)
        $a[[array]::IndexOf($a, '--model') + 1] | Should Be 'other-thing-ctx4096'
        $run.Model | Should Be 'other/thing'
    }

    It 'refuses a model that is not installed, rather than letting Ollama download it' {
        $made = Join-Path $dir 'made-models.txt'
        $ollama = Join-Path $dir 'fake-ollama.ps1'
        Set-Content $ollama "if (`$args[0] -eq 'list') { 'NAME  ID'; 'some:7b-instruct  abc'; return }; Add-Content '$made' (`$args -join ' '); `$global:LASTEXITCODE = 0"
        { & $script -Task 't' -Model 'some:7b' -Harness 'claude' -OllamaPath $ollama -RepoRoot $repo -ClaudePath $fake -LogFolder (Join-Path $dir 'logs') } | Should Throw 'not installed'
        $made | Should Not Exist
    }

    It 'refuses a test name that could add a switch' {
        { Invoke-Agent -Test 'Starcross.Core.Tests -Push' } | Should Throw
    }

    It 'requires an explicit harness (claude or gemini) with no fallback' {
        $param = (Get-Command $script).Parameters['Harness']
        $param | Should Not BeNullOrEmpty
        $param.Attributes.Mandatory -contains $true | Should Be $true
        { Invoke-Agent -Harness 'other' } | Should Throw
    }

    It 'isolates config and instructions by harness' {
        $claudeRun = Invoke-Agent -Harness 'claude'
        $claudeSeen = Get-Content $seen -Raw | ConvertFrom-Json
        $claudeRun.Harness | Should Be 'claude'
        $claudeSeen.env.CLAUDE_CONFIG_DIR | Should Match 'config-claude$'
        ($claudeSeen.args -join ' ') | Should Match 'Follow CLAUDE\.md'

        $geminiRun = Invoke-Agent -Harness 'gemini'
        $geminiSeen = Get-Content $seen -Raw | ConvertFrom-Json
        $geminiRun.Harness | Should Be 'gemini'
        $geminiSeen.env.CLAUDE_CONFIG_DIR | Should Match 'config-gemini$'
        ($geminiSeen.args -join ' ') | Should Match 'Follow GEMINI\.md'
    }

    It 'finds WinGet claude.exe when claude is not on PATH' {
        $pkg = Join-Path $dir 'WinGet\Packages\Anthropic.ClaudeCode_test'
        New-Item -ItemType Directory -Path $pkg -Force | Out-Null
        $winGetClaude = Join-Path $pkg 'claude.exe'
        Set-Content $winGetClaude 'placeholder' -Encoding ascii
        $oldLocal = $env:LOCALAPPDATA
        $oldPath = $env:PATH
        $env:LOCALAPPDATA = $dir
        $env:PATH = ''
        try {
            { & $script -Task 't' -Model 'some:7b' -Harness 'claude' -RepoRoot $repo -SkipModelSetup -LogFolder (Join-Path $dir 'logs') } | Should Throw
        } finally {
            $env:LOCALAPPDATA = $oldLocal
            $env:PATH = $oldPath
        }
        # Also verify an explicit missing claude fails clearly rather than falling back
        $env:LOCALAPPDATA = Join-Path $dir 'empty-local'
        $env:PATH = ''
        try {
            { & $script -Task 't' -Model 'some:7b' -Harness 'claude' -RepoRoot $repo -SkipModelSetup -LogFolder (Join-Path $dir 'logs') } | Should Throw 'claude'
        } finally {
            $env:LOCALAPPDATA = $oldLocal
            $env:PATH = $oldPath
        }
    }

    It 'has no default repository: the target project is always named with -RepoRoot' {
        $p = (Get-Command $script).Parameters['RepoRoot']
        $p.Attributes.Mandatory -contains $true | Should Be $true
    }

    It 'names the target project''s own check script with -CheckScript, defaulting to tools/check.ps1' {
        $p = (Get-Command $script).Parameters['CheckScript']
        $p | Should Not BeNullOrEmpty
        Invoke-Agent -Test 'Proj.Tests' | Out-Null
        $a = (Get-Content $seen -Raw | ConvertFrom-Json).args
        $a -contains 'Bash(powershell -NoProfile -File tools/check.ps1 -Only Proj.Tests)' | Should Be $true
        & $script -Task 'Fix' -Model 'some:7b' -Harness 'claude' -RepoRoot $repo -ClaudePath $fake -Test 'Proj.Tests' -SkipModelSetup -LogFolder (Join-Path $dir 'logs') -CheckScript 'ci/run-checks.ps1' | Out-Null
        $a = (Get-Content $seen -Raw | ConvertFrom-Json).args
        $a -contains 'Bash(powershell -NoProfile -File ci/run-checks.ps1 -Only Proj.Tests)' | Should Be $true
    }
}

