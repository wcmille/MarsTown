# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/local-agent-selftest.Tests.ps1"  (Pester 3)
# Uses fake Ollama/Claude stand-ins so no model is loaded and the GPU is never touched.
$script = Join-Path $PSScriptRoot 'local-agent-selftest.ps1'

Describe 'local-agent-selftest' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("local-agent-selftest-" + [guid]::NewGuid())
        $repo = Join-Path $dir 'repo'
        New-Item -ItemType Directory -Path (Join-Path $repo 'dev_tools') -Force | Out-Null
        git -C $repo init -q
        git -C $repo -c user.name=t -c user.email=t@t commit -q --allow-empty -m base
        $fakeClaude = Join-Path $dir 'fake-claude.ps1'
        Set-Content $fakeClaude '"Paris"' -Encoding utf8
        $fakeOllama = Join-Path $dir 'fake-ollama.ps1'
        Set-Content $fakeOllama "if (`$args[0] -eq 'list') { 'NAME  ID'; 'qwen3.8:27b  abc'; return }; `$global:LASTEXITCODE = 0" -Encoding utf8
    }
    AfterEach {
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'passes preflight when Ollama has the model, claude is found, and GPU is free' {
        $res = & $script -Model 'qwen3.8:27b' -RepoRoot $repo -OllamaPath $fakeOllama -ClaudePath $fakeClaude
        $res.Ok | Should Be $true
        $res.Live | Should Be $false
        $res.Model | Should Be 'qwen3.8:27b'
    }

    It 'fails preflight when the requested model is not installed' {
        Set-Content $fakeOllama "if (`$args[0] -eq 'list') { 'NAME  ID'; 'other:7b  abc'; return }" -Encoding utf8
        { & $script -Model 'qwen3.8:27b' -RepoRoot $repo -OllamaPath $fakeOllama -ClaudePath $fakeClaude } | Should Throw 'not installed'
    }

    It 'refuses when dev_tools\.gpu.lock is held in any worktree' {
        Set-Content (Join-Path $repo 'dev_tools\.gpu.lock') 'busy' -Encoding utf8
        { & $script -Model 'qwen3.8:27b' -RepoRoot $repo -OllamaPath $fakeOllama -ClaudePath $fakeClaude } | Should Throw 'GPU'
    }

    It 'passes -Live when the model replies with Paris' {
        $seen = Join-Path $dir 'live-seen.json'
        Set-Content $fakeClaude @"
`$task = @(`$input) -join [Environment]::NewLine
@{ url = `$env:ANTHROPIC_BASE_URL; task = `$task } | ConvertTo-Json | Set-Content '$seen' -Encoding utf8
'{"type":"result","result":"Paris","is_error":false}'
"@ -Encoding utf8
        $res = & $script -Model 'qwen3.8:27b' -RepoRoot $repo -OllamaPath $fakeOllama -ClaudePath $fakeClaude -Live
        $res.Ok | Should Be $true
        $res.Live | Should Be $true
        $s = Get-Content $seen -Raw | ConvertFrom-Json
        $s.url | Should Be 'http://localhost:11434'
        $s.task | Should Match 'capital of France'
    }

    It 'fails -Live when the reply does not contain Paris' {
        Set-Content $fakeClaude '''{"type":"result","result":"London","is_error":false}''' -Encoding utf8
        { & $script -Model 'qwen3.8:27b' -RepoRoot $repo -OllamaPath $fakeOllama -ClaudePath $fakeClaude -Live } | Should Throw 'Paris'
    }

    It 'has no default repository: -RepoRoot is required' {
        (Get-Command $script).Parameters['RepoRoot'].Attributes.Mandatory -contains $true | Should Be $true
    }

    It 'works when invoked with powershell -File from its own folder and -RepoRoot naming another repository' {
        $out = powershell -NoProfile -ExecutionPolicy Bypass -File $script -Model 'qwen3.8:27b' -RepoRoot $repo -OllamaPath $fakeOllama -ClaudePath $fakeClaude
        $LASTEXITCODE | Should Be 0
        ($out -join ' ') | Should Match 'True'
    }

    It 'checks the GPU lock file named with -GpuLock, relative to each worktree' {
        Set-Content (Join-Path $repo 'locks.busy') 'busy' -Encoding utf8
        { & $script -Model 'qwen3.8:27b' -RepoRoot $repo -OllamaPath $fakeOllama -ClaudePath $fakeClaude -GpuLock 'locks.busy' } | Should Throw 'GPU'
    }
}
