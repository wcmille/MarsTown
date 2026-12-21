# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/qwen-check.Tests.ps1"  (Pester 3)
# A stand-in takes the place of local-agent.ps1, so no model is loaded.
$script = Join-Path $PSScriptRoot 'qwen-check.ps1'

$fakeRunner = @'
param($Task, $Model, $Harness, $Context, $TimeLimitMinutes, $RepoRoot, $Base, $ClaudePath)
$dir = Split-Path -Parent $PSCommandPath
$number = [regex]::Match($Task, '(?i)Method: Do(\d+)').Groups[1].Value
$seen = @(git -C $RepoRoot ls-tree -r --name-only $Base | Where-Object { $_ -like 'docs/Qwen_*' -or $_ -like 'src/*' })
Add-Content (Join-Path $dir 'calls.txt') "$number|$Base|$Harness|$($seen -join ',')"
if ($env:FAKE_STOP) { Set-Content $env:FAKE_STOP x }
$answer = switch ($number) {
    '2' { "VERDICT: NOT REAL`nREASON: a caller guards it`nCALLER: none" }
    '3' { 'I could not tell.' }
    default { "verdict first thoughts`nVERDICT: REAL`nREASON: it divides by zero`nCALLER: src/Stack.cs Run" }
}
[pscustomobject]@{ Result = $answer; Failed = $false; TimedOut = ($number -eq '4'); Refused = 0; Minutes = 1.5; Branch = ''; Worktree = ''; Log = '' }
'@

Describe 'qwen-check' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("qwen-check-test-" + [guid]::NewGuid())
        New-Item -ItemType Directory -Path (Join-Path $dir 'docs'), (Join-Path $dir 'src') -Force | Out-Null
        $findings = Join-Path $dir 'docs\Qwen_Findings_2026-01-01.md'
        $out = Join-Path $dir 'out\check.md'
        $runner = Join-Path $dir 'fake-runner.ps1'
        Set-Content $runner $fakeRunner -Encoding utf8
        Set-Content (Join-Path $dir 'src\Stack.cs') 'class Stack {}'
        function Add-Report([int]$Number) {
            Add-Content $findings -Encoding utf8 -Value @(
                '## src/Stack.cs lines 1-300', '', "### Q-$Number", '', '```text',
                "SUMMARY: thing $Number", "METHOD: Do$Number", 'INPUT: zero frames', '```', '')
        }
        foreach ($n in 1..5) { Add-Report $n }
        git -C $dir init -q 2>$null
        git -C $dir add -A 2>$null
        git -C $dir -c user.name=t -c user.email=t@t commit -q -m first 2>$null
        $base = "$(git -C $dir rev-parse HEAD)"
        function Invoke-Check([int[]]$Numbers, [string]$Hours = '24') {
            $arguments = @{ Harness = 'claude'; Findings = $findings; Out = $out; Base = $base; RepoRoot = $dir; Runner = $runner; Hours = [double]$Hours }
            if ($Numbers) { $arguments.Numbers = $Numbers }
            & $script @arguments | Out-Null
        }
        function Get-Block([int]$Number) {
            $text = [IO.File]::ReadAllText($out)
            [regex]::Match($text, "(?ms)^## Q-$Number\r?\n.*?(?=^## Q-|\z)").Value
        }
    }
    AfterEach {
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'writes the verdict, reason and caller of each report, the last verdict line winning' {
        Invoke-Check @(1)
        $block = Get-Block 1
        $block | Should Match 'VERDICT: REAL'
        $block | Should Match 'REASON: it divides by zero'
        $block | Should Match 'CALLER: src/Stack.cs Run'
        $block | Should Match 'FILE: src/Stack.cs'
    }

    It 'reads NOT REAL, and says unparsed when the model gave no verdict' {
        Invoke-Check @(2, 3)
        Get-Block 2 | Should Match 'VERDICT: NOT REAL'
        Get-Block 3 | Should Match 'VERDICT: unparsed'
        Get-Block 3 | Should Match 'DETAIL: I could not tell'
    }

    It 'checks the reports named, in the order named, and no others' {
        Invoke-Check @(5, 1)
        $text = [IO.File]::ReadAllText($out)
        $text.IndexOf('## Q-5') | Should BeLessThan $text.IndexOf('## Q-1')
        $text | Should Not Match '## Q-2'
    }

    It 'checks every report in the file when none are named' {
        Invoke-Check
        @([regex]::Matches([IO.File]::ReadAllText($out), '(?m)^## Q-\d+')).Count | Should Be 5
    }

    It 'gives the model the report text and a base without the earlier verdicts' {
        Invoke-Check @(1)
        $call = @(Get-Content (Join-Path $dir 'calls.txt'))[0]
        $parts = $call.Split('|')
        $parts[0] | Should Be '1'
        $parts[1] | Should Not Be $base
        $parts[2] | Should Be 'claude'
        $parts[3] | Should Be 'src/Stack.cs'
    }

    It 'does not run a report again that is already in the output, so the same command resumes' {
        Invoke-Check @(1)
        Invoke-Check @(1, 2)
        @(Get-Content (Join-Path $dir 'calls.txt')).Count | Should Be 2
        @([regex]::Matches([IO.File]::ReadAllText($out), '(?m)^## Q-1\b')).Count | Should Be 1
    }

    It 'stops after the current report when the stop file is made' {
        $env:FAKE_STOP = Join-Path $dir 'out\stop'
        New-Item -ItemType Directory -Path (Join-Path $dir 'out') -Force | Out-Null
        try { Invoke-Check @(1, 2, 5) } finally { Remove-Item env:FAKE_STOP }
        [IO.File]::ReadAllText($out) | Should Match '## Q-1'
        [IO.File]::ReadAllText($out) | Should Not Match '## Q-2'
    }

    It 'records a timed-out run as timeout' {
        Invoke-Check @(4)
        Get-Block 4 | Should Match 'VERDICT: timeout'
    }

    It 'has no default repository: -RepoRoot is required' {
        (Get-Command $script).Parameters['RepoRoot'].Attributes.Mandatory -contains $true | Should Be $true
    }

    It 'reads the newest findings file of -DataRoot and writes to its Qwen_Check folder when -Findings and -Out are left out' {
        $data = Join-Path $dir 'data'
        New-Item -ItemType Directory -Path $data | Out-Null
        Copy-Item $findings (Join-Path $data 'Qwen_Findings_2026-01-01.md')
        Copy-Item $findings (Join-Path $data 'Qwen_Findings_2026-01-02.md')
        & $script -Harness claude -DataRoot $data -Base $base -RepoRoot $dir -Runner $runner -Numbers 1 | Out-Null
        (Join-Path $data 'Qwen_Check\qwen_2026-01-02.md') | Should Exist
        [IO.File]::ReadAllText((Join-Path $data 'Qwen_Check\qwen_2026-01-02.md')) | Should Match '## Q-1'
    }

    It 'hides the paths named with -HidePaths from the model''s base' {
        & $script -Harness claude -Findings $findings -Out $out -Base $base -RepoRoot $dir -Runner $runner -Numbers 1 -HidePaths 'src/*' | Out-Null
        @(Get-Content (Join-Path $dir 'calls.txt'))[0].Split('|')[3] | Should Be 'docs/Qwen_Findings_2026-01-01.md'
    }

    It 'describes the project to the model with -ProjectDescription' {
        $task = Join-Path $dir 'task.txt'
        Set-Content $runner ($fakeRunner + "`n[IO.File]::WriteAllText('$task', `$Task)") -Encoding utf8
        & $script -Harness claude -Findings $findings -Out $out -Base $base -RepoRoot $dir -Runner $runner -Numbers 1 -ProjectDescription 'a tiny compiler' | Out-Null
        $said = Get-Content $task -Raw
        $said | Should Match 'part of a tiny compiler\.'
        $said | Should Not Match 'astrophotography'
    }
}
