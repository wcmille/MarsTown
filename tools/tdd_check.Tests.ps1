# Run: powershell -NoProfile -Command "Invoke-Pester tools/tdd_check.Tests.ps1"  (Pester 3)
$script = Join-Path $PSScriptRoot 'tdd_check.ps1'

function New-Repo {
    $dir = Join-Path ([IO.Path]::GetTempPath()) ("tddcheck-" + [guid]::NewGuid())
    New-Item -ItemType Directory -Path $dir | Out-Null
    git -C $dir init -q 2>&1 | Out-Null
    Add-Commit $dir 'chore: start' @{ 'README.md' = 'x' }
    return $dir
}

function Add-Commit($dir, $message, $files) {
    foreach ($name in $files.Keys) {
        $path = Join-Path $dir $name
        New-Item -ItemType Directory -Path (Split-Path $path) -Force | Out-Null
        Add-Content -Path $path -Value $files[$name]
    }
    git -C $dir add -A 2>&1 | Out-Null
    git -C $dir -c user.name=t -c user.email=t@example.com commit -q -m $message 2>&1 | Out-Null
}

function Run-Check($dir, $since) {
    $out = & powershell -NoProfile -File $script -Repo $dir -Since $since 2>&1 | Out-String
    return @{ Exit = $LASTEXITCODE; Output = $out }
}

Describe 'tdd_check' {
    BeforeEach {
        $repo = New-Repo
        $base = (git -C $repo rev-parse HEAD).Trim()
    }
    AfterEach { Remove-Item $repo -Recurse -Force -ErrorAction SilentlyContinue }

    It 'passes a test commit followed by a fix with a Red line' {
        Add-Commit $repo 'test: pin the bug' @{ 'tests/A.Tests/AT.cs' = 'test' }
        Add-Commit $repo "fix: the bug`n`nRed: AT.Fails failed with wrong value" @{ 'src/A/A.cs' = 'code' }
        $r = Run-Check $repo $base
        $r.Exit | Should Be 0
    }

    It 'fails a source change with no test in this or an earlier commit' {
        Add-Commit $repo "fix: no test`n`nRed: made up" @{ 'src/A/A.cs' = 'code' }
        $r = Run-Check $repo $base
        $r.Exit | Should Be 1
        $r.Output | Should Match 'no test'
    }

    It 'fails a fix that has no Red line' {
        Add-Commit $repo 'fix: the bug' @{ 'tests/A.Tests/AT.cs' = 'test'; 'src/A/A.cs' = 'code' }
        $r = Run-Check $repo $base
        $r.Exit | Should Be 1
        $r.Output | Should Match 'Red:'
    }

    It 'fails a feature that has no Red line' {
        Add-Commit $repo 'feat: new thing' @{ 'tests/A.Tests/AT.cs' = 'test'; 'src/A/A.cs' = 'code' }
        (Run-Check $repo $base).Exit | Should Be 1
    }

    It 'accepts a Pinned line on a refactor and rejects a refactor without one' {
        Add-Commit $repo 'test: pin behavior' @{ 'tests/A.Tests/AT.cs' = 'test' }
        Add-Commit $repo "refactor: move it`n`nPinned: AT.Works, broke it on purpose and saw it fail" @{ 'src/A/A.cs' = 'code' }
        (Run-Check $repo $base).Exit | Should Be 0
        Add-Commit $repo 'refactor: move more' @{ 'src/A/B.cs' = 'code' }
        $r = Run-Check $repo $base
        $r.Exit | Should Be 1
        $r.Output | Should Match 'Pinned:'
    }

    It 'ignores a documents-only commit' {
        Add-Commit $repo 'docs: notes' @{ 'docs/n.md' = 'text' }
        (Run-Check $repo $base).Exit | Should Be 0
    }

    It 'ignores commits at or before the since commit' {
        Add-Commit $repo 'fix: old and bad' @{ 'src/A/A.cs' = 'code' }
        $since = (git -C $repo rev-parse HEAD).Trim()
        Add-Commit $repo 'docs: later' @{ 'docs/n.md' = 'text' }
        (Run-Check $repo $since).Exit | Should Be 0
    }

    It 'names the commit that failed' {
        Add-Commit $repo 'fix: bad one' @{ 'tests/A.Tests/AT.cs' = 'test'; 'src/A/A.cs' = 'code' }
        $short = (git -C $repo rev-parse --short HEAD).Trim()
        (Run-Check $repo $base).Output | Should Match $short
    }

    It 'counts a PowerShell test file as a test' {
        Add-Commit $repo "feat: tool`n`nRed: tool.Tests failed, script missing" @{ 'tools/x.Tests.ps1' = 'test'; 'tools/x.ps1' = 'code' }
        (Run-Check $repo $base).Exit | Should Be 0
    }
}

Describe 'tdd_check and merged branches' {
    It 'does not judge commits that arrive through a merge, only the line the branch itself committed' {
        $repo = New-Repo
        $base = (git -C $repo rev-parse HEAD).Trim()
        git -C $repo checkout -q -b side 2>&1 | Out-Null
        Add-Commit $repo 'fix: untested side commit' @{ 'src/A/A.cs' = 'code' }
        git -C $repo checkout -q - 2>&1 | Out-Null
        Add-Commit $repo 'docs: own work' @{ 'docs/n.md' = 'text' }
        git -C $repo -c user.name=t -c user.email=t@example.com merge -q --no-ff side -m 'Merge side' 2>&1 | Out-Null
        (Run-Check $repo $base).Exit | Should Be 0
        Remove-Item $repo -Recurse -Force -ErrorAction SilentlyContinue
    }
}
