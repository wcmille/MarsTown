# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/qwen-hunt.Tests.ps1"  (Pester 3)
# A stand-in takes the place of local-agent.ps1, so no model is loaded.
$script = Join-Path $PSScriptRoot 'qwen-hunt.ps1'

Describe 'qwen-hunt' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("qwen-hunt-test-" + [guid]::NewGuid())
        $repo = Join-Path $dir 'repo'
        New-Item -ItemType Directory -Path (Join-Path $repo 'src') -Force | Out-Null
        git -C $repo init -q
        git -C $repo checkout -q -b main
        function Save-Change([string]$Name) {
            Add-Content (Join-Path $repo "src\$Name") "// $([guid]::NewGuid())"
            git -C $repo -c core.autocrlf=false add -A
            git -C $repo -c user.name=t -c user.email=t@t commit -q -m $Name
        }
        Save-Change 'Quiet.cs'
        Save-Change 'Busy.cs'
        Save-Change 'Busy.cs'
        $log = Join-Path $dir 'findings.md'
        $stop = Join-Path $dir 'stop'
        $data = Join-Path $dir 'data'
        $calls = Join-Path $dir 'calls.txt'
        $runner = Join-Path $dir 'fake-runner.ps1'
        function Set-Runner([string]$Body) {
            @"
param(`$Task, `$Model, `$Harness, `$Context, `$TimeLimitMinutes, `$RepoRoot, `$Base, `$ClaudePath)
`$file = [regex]::Match(`$Task, 'src/\w+\.cs').Value
Add-Content '$calls' "`$file `$Context `$Harness"
$Body
"@ | Set-Content $runner -Encoding utf8
        }
        $finding = "[pscustomobject]@{ Result = `"FINDING``nMETHOD: A``nINPUT: one``n``nFINDING``nMETHOD: B``nINPUT: two`"; Failed = `$false; Minutes = 1.5 }"
        Set-Runner $finding
        function Invoke-Hunt([double]$Hours = 1, [hashtable]$More = @{}) {
            $all = @{ Model = 'some:7b'; Harness = 'claude'; RepoRoot = $repo; Runner = $runner; LogPath = $log; StopFile = $stop; Hours = $Hours; WaitSeconds = 1 }
            foreach ($key in $More.Keys) { $all[$key] = $More[$key] }
            & $script @all | Out-Null
        }
        function Get-Calls { if (Test-Path $calls) { @(Get-Content $calls) } else { @() } }
    }
    AfterEach {
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'takes the most changed file first and logs each finding' {
        Invoke-Hunt
        @(Get-Calls)[0] | Should Be 'src/Busy.cs 131072 claude'
        @(Get-Calls)[1] | Should Be 'src/Quiet.cs 131072 claude'
        $text = Get-Content $log -Raw
        $text | Should Match '### Q-1'
        $text | Should Match '### Q-4'
        $text | Should Not Match 'Status:'
        $text | Should Match 'METHOD: B'
    }

    It 'has written each file before it starts the next' {
        $snapshot = Join-Path $dir 'snapshot.md'
        Set-Runner "if (`$file -eq 'src/Quiet.cs') { Copy-Item '$log' '$snapshot' }`n$finding"
        Invoke-Hunt
        (Get-Content $snapshot -Raw) | Should Match 'src/Busy\.cs'
    }

    It 'skips a file that has not changed since it was checked' {
        Invoke-Hunt
        Save-Change 'Quiet.cs'
        Remove-Item $calls
        Invoke-Hunt
        @(Get-Calls).Count | Should Be 1
        @(Get-Calls)[0] | Should Match 'Quiet'
        (Get-Content $log -Raw) | Should Match '### Q-6'
    }

    It 'tries a failed file again another time' {
        Set-Runner "[pscustomobject]@{ Result = 'API Error: 500'; Failed = `$true; Minutes = 1 }"
        Invoke-Hunt
        Set-Runner $finding
        Remove-Item $calls
        Invoke-Hunt
        @(Get-Calls).Count | Should Be 2
    }

    It 'stops after the current file when the stop file appears' {
        Set-Runner "Set-Content '$stop' x`n$finding"
        Invoke-Hunt
        @(Get-Calls).Count | Should Be 1
        (Get-Content $log -Raw) | Should Match '### Q-2'
    }

    It 'starts nothing once the hours are used up' {
        Invoke-Hunt -Hours 0
        @(Get-Calls).Count | Should Be 0
    }

    It 'waits while GPU tests hold their lock' {
        New-Item -ItemType Directory -Path (Join-Path $repo 'dev_tools') -Force | Out-Null
        Set-Content (Join-Path $repo 'dev_tools\.gpu.lock') x
        Invoke-Hunt -Hours (2 / 3600)
        @(Get-Calls).Count | Should Be 0
    }

    It 'passes on a claude that can be run' {
        $seen = Join-Path $dir 'claude.txt'
        Set-Runner "Set-Content '$seen' `$ClaudePath`n$finding"
        Invoke-Hunt
        [bool](Get-Command (Get-Content $seen) -ErrorAction SilentlyContinue) | Should Be $true
    }

    It 'checks a long file in parts, so one run stays inside the context' {
        Set-Content (Join-Path $repo 'src\Long.cs') (1..700 | ForEach-Object { "// $_" })
        git -C $repo -c core.autocrlf=false add -A
        git -C $repo -c user.name=t -c user.email=t@t commit -q -m Long
        $parts = Join-Path $dir 'parts.txt'
        Set-Runner "Add-Content '$parts' ([regex]::Match(`$Task, 'lines \d+ to \d+').Value)`n$finding"
        Invoke-Hunt
        $seen = @(Get-Content $parts | Where-Object { $_ })
        ($seen -join '; ') | Should Be 'lines 1 to 300; lines 301 to 600; lines 601 to 700'
        (Get-Content $log -Raw) | Should Match 'Checked: src/Long\.cs lines 301-600 @ '
        Remove-Item $calls
        Invoke-Hunt
        @(Get-Calls).Count | Should Be 0
    }

    function Get-PartsOfFile([int]$Lines) {
        Set-Content (Join-Path $repo 'src\Long.cs') (1..$Lines | ForEach-Object { "// $_" })
        git -C $repo -c core.autocrlf=false add -A
        git -C $repo -c user.name=t -c user.email=t@t commit -q -m Long
        $parts = Join-Path $dir 'parts.txt'
        Set-Runner "if (`$file -eq 'src/Long.cs') { Add-Content '$parts' ([regex]::Match(`$Task, 'lines \d+ to \d+|Find bugs in one file').Value) }`n$finding"
        Invoke-Hunt
        (@(Get-Content $parts) -join '; ')
    }

    It 'joins a tail of 50 lines or fewer to the part before it' {
        Get-PartsOfFile 650 | Should Be 'lines 1 to 300; lines 301 to 650'
    }

    It 'leaves a longer tail as its own part' {
        Get-PartsOfFile 651 | Should Be 'lines 1 to 300; lines 301 to 600; lines 601 to 651'
    }

    It 'takes a file of up to 350 lines whole' {
        Get-PartsOfFile 340 | Should Be 'Find bugs in one file'
    }

    It 'says when a failed part was longer than the usual part size' {
        Set-Content (Join-Path $repo 'src\Long.cs') (1..340 | ForEach-Object { "// $_" })
        git -C $repo -c core.autocrlf=false add -A
        git -C $repo -c user.name=t -c user.email=t@t commit -q -m Long
        Set-Runner "[pscustomobject]@{ Result = 'API Error: 500'; Failed = `$true; Minutes = 1 }"
        Invoke-Hunt
        $text = Get-Content $log -Raw
        $text | Should Match '## src/Long\.cs\r?\n\r?\nNot checked[^\r\n]*340 lines, over the usual 300'
        $text | Should Not Match '## src/Busy\.cs\r?\n\r?\nNot checked[^\r\n]*over the usual'
    }

    It 'limits how much of other files the model reads' {
        $task = Join-Path $dir 'task.txt'
        Set-Runner "Set-Content '$task' `$Task`n$finding"
        Invoke-Hunt
        (Get-Content $task -Raw) | Should Match 'at most 4 other files'
    }

    It 'asks for a plain summary and for the caller that makes the bug happen' {
        $task = Join-Path $dir 'task.txt'
        Set-Runner "Set-Content '$task' `$Task`n$finding"
        Invoke-Hunt
        $asked = Get-Content $task -Raw
        $asked | Should Match '(?m)^SUMMARY: '
        $asked | Should Match '(?m)^CALLER: '
        $asked | Should Not Match 'cannot name a caller'
    }

    It 'reads what the model writes as UTF-8' {
        $answer = Join-Path $dir 'answer.txt'
        [IO.File]::WriteAllText($answer, "FINDING`nMETHOD: A`nACTUAL: one $([char]0x2014) two", (New-Object Text.UTF8Encoding $false))
        Set-Runner "[pscustomobject]@{ Result = ((cmd /c type '$answer') -join [char]10); Failed = `$false; Minutes = 1 }"
        Invoke-Hunt
        (Get-Content $log -Raw -Encoding UTF8) | Should Match "one $([char]0x2014) two"
    }

    It 'checks only the parts named, cut to the size asked for' {
        Set-Content (Join-Path $repo 'src\Long.cs') (1..700 | ForEach-Object { "// $_" })
        git -C $repo -c core.autocrlf=false add -A
        git -C $repo -c user.name=t -c user.email=t@t commit -q -m Long
        $parts = Join-Path $dir 'parts.txt'
        Set-Runner "Add-Content '$parts' ([regex]::Match(`$Task, 'lines \d+ to \d+').Value)`n$finding"
        Invoke-Hunt -More @{ Only = 'src/Long.cs lines 301-600', 'src/Quiet.cs'; PartLines = 200 }
        (@(Get-Content $parts | Where-Object { $_ }) -join '; ') | Should Be 'lines 201 to 400; lines 401 to 600'
        @(Get-Calls).Count | Should Be 3
    }

    It 'tells the model how a file is meant to behave' {
        $rules = Join-Path $dir 'rules.md'
        Set-Content $rules '# Rules', '', '## src/Busy.cs', '- A frame with no date sorts last.', '', '## src/Other.cs', '- Something else.'
        $tasks = Join-Path $dir 'tasks.txt'
        Set-Runner "Add-Content '$tasks' `"== `$file`", `$Task`n$finding"
        Invoke-Hunt -More @{ RulesPath = $rules }
        $busy, $quiet = (Get-Content $tasks -Raw) -split '== src/Quiet\.cs'
        $busy | Should Match 'meant to behave[\s\S]*A frame with no date sorts last'
        $busy | Should Not Match 'Something else'
        $quiet | Should Not Match 'meant to behave'
    }

    It 'leaves judging what is far-fetched to the later check' {
        $task = Join-Path $dir 'task.txt'
        Set-Runner "Set-Content '$task' `$Task`n$finding"
        Invoke-Hunt
        $asked = Get-Content $task -Raw
        $asked | Should Not Match 'Do not report a problem'
        $asked | Should Match '- Files:[^\r\n]*hand-edited'
    }

    It 'has no default repository: -RepoRoot is required' {
        (Get-Command $script).Parameters['RepoRoot'].Attributes.Mandatory -contains $true | Should Be $true
    }

    It 'writes findings and the stop file under data/<repository name in lower case> of the lab by default' {
        $lab = Join-Path $dir 'lab'
        New-Item -ItemType Directory -Path (Join-Path $lab 'scripts') -Force | Out-Null
        Copy-Item $script (Join-Path $lab 'scripts\qwen-hunt.ps1')
        foreach ($needed in 'lab-paths.ps1', 'qwen-parts.ps1') { Copy-Item (Join-Path $PSScriptRoot $needed) (Join-Path $lab "scripts\$needed") }
        $named = Join-Path $dir 'MyProject'
        Move-Item $repo $named
        powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $lab 'scripts\qwen-hunt.ps1') -Model some:7b -Harness claude -RepoRoot $named -Runner $runner *> (Join-Path $dir 'out.txt')
        (Join-Path $lab "data\myproject\Qwen_Findings_$(Get-Date -Format yyyy-MM-dd).md") | Should Exist
        @(Get-Calls).Count | Should Be 2
        (Join-Path $named 'docs') | Should Not Exist
    }
    It 'checks the files of a list in the order given, however little they changed' {
        Save-Change 'Old.cs'
        Invoke-Hunt -More @{ Files = 'src/Quiet.cs', 'src/Missing.cs', 'src/Busy.cs' }
        (@(Get-Calls) -join '; ') | Should Be 'src/Quiet.cs 131072 claude; src/Busy.cs 131072 claude'
    }

    It 'starts a file for each day, without repeating what an earlier day checked or its numbers' {
        Invoke-Hunt -More @{ LogPath = ''; DataRoot = $data }
        $today = Join-Path $data "Qwen_Findings_$(Get-Date -Format yyyy-MM-dd).md"
        $earlier = Join-Path $data 'Qwen_Findings_2000-01-01.md'
        Move-Item $today $earlier
        Save-Change 'Quiet.cs'
        Remove-Item $calls
        Invoke-Hunt -More @{ LogPath = ''; DataRoot = $data }
        @(Get-Calls).Count | Should Be 1
        $text = Get-Content $today -Raw
        $text | Should Match '# Qwen findings'
        $text | Should Match '### Q-5\b'
        $text | Should Not Match '### Q-1\b'
    }

    It 'requires an explicit harness and forwards it to the runner' {
        $param = (Get-Command $script).Parameters['Harness']
        $param | Should Not BeNullOrEmpty
        $param.Attributes.Mandatory -contains $true | Should Be $true
        Invoke-Hunt -More @{ Harness = 'gemini' }
        @(Get-Calls)[0] | Should Be 'src/Busy.cs 131072 gemini'
    }

    It 'describes the project to the model with -ProjectDescription, not with a fixed one' {
        $task = Join-Path $dir 'task.txt'
        Set-Runner "Set-Content '$task' `$Task`n$finding"
        Invoke-Hunt -More @{ ProjectDescription = 'a tiny compiler' }
        $asked = Get-Content $task -Raw
        $asked | Should Match 'It is part of a tiny compiler\.'
        $asked | Should Not Match 'astrophotography'
    }

    It 'waits for the GPU lock file named with -GpuLock' {
        Set-Content (Join-Path $repo 'my.lock') x
        Invoke-Hunt -Hours (2 / 3600) -More @{ GpuLock = 'my.lock' }
        @(Get-Calls).Count | Should Be 0
    }
}

