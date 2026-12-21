# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/qwen-triage.Tests.ps1"  (Pester 3)
$script = Join-Path $PSScriptRoot 'qwen-triage.ps1'

Describe 'qwen-triage' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("qwen-triage-test-" + [guid]::NewGuid())
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        $report = Join-Path $dir 'findings.md'
        $index = Join-Path $dir 'triage.md'
        function Add-Report([int]$Number, [string]$File, [string]$Actual) {
            Add-Content $report -Encoding utf8 -Value @(
                "## $File lines 1-300", '', "### Q-$Number", '', 'Status: unchecked', '', '```text',
                "METHOD: Do$Number", 'INPUT: x', "ACTUAL: $Actual", '```', '')
        }
        function Invoke-Triage { & $script -ReportPath $report -IndexPath $index | Out-Null }
        function Get-Row([int]$Number) { @(Get-Content $index -Encoding UTF8 | Where-Object { $_ -like "| $Number |*" })[0] }
    }
    AfterEach {
        Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    }

    It 'makes a row for each report, with the lines that hold it' {
        Add-Report 1 'src/Starcross.Stack/Stacker.cs' 'It divides by zero.'
        Add-Report 2 'src/Starcross.Stack/Stacker.cs' 'It returns NaN.'
        Invoke-Triage
        Get-Row 1 | Should Be '| 1 | 1 | src/Starcross.Stack/Stacker.cs | Do1 | It divides by zero. | 3-11 | unchecked | | |'
        Get-Row 2 | Should Match '\| 15-23 \|'
    }

    It 'puts the files first that match neither pattern, then -Priority2Pattern, then -Priority3Pattern' {
        Add-Report 1 'src/Starcross.App.Core/Labels.cs' 'a'
        Add-Report 2 'src/Starcross.App.Core/Catalog/CatalogSyncService.cs' 'b'
        Add-Report 3 'src/Starcross.App.Core/Projects/ProjectSessionController.cs' 'c'
        Add-Report 4 'src/Starcross.Pipeline/PipelineRunner.cs' 'd'
        Add-Report 5 'src/Starcross.App/Views/MainWindow.xaml.cs' 'e'
        & $script -ReportPath $report -IndexPath $index -Priority2Pattern '/Catalog/|^src/Starcross\.App\.Core/Projects/' -Priority3Pattern '^src/Starcross\.App(\.Core)?/' | Out-Null
        (1..5 | ForEach-Object { (Get-Row $_).Split('|')[2].Trim() }) -join '' | Should Be '32213'
    }

    It 'gives every report priority 1 when no pattern is given' {
        Add-Report 1 'src/Starcross.App/Views/MainWindow.xaml.cs' 'e'
        Invoke-Triage
        (Get-Row 1).Split('|')[2].Trim() | Should Be '1'
    }

    It 'keeps what was written in a row and only adds the new reports' {
        Add-Report 1 'src/Starcross.Stack/Stacker.cs' 'a'
        Invoke-Triage
        (Get-Content $index -Encoding UTF8) -replace '\| unchecked \| \| \|', '| fixed | abc123 | done |' | Set-Content $index -Encoding utf8
        Add-Report 2 'src/Starcross.Stack/Stacker.cs' 'b'
        Invoke-Triage
        Get-Row 1 | Should Match '\| fixed \| abc123 \| done \|'
        Get-Row 2 | Should Match 'unchecked'
        @(Get-Content $index | Where-Object { $_ -match '^\| \d' }).Count | Should Be 2
    }

    It 'takes the gist from the summary when a report has one' {
        Add-Content $report -Encoding utf8 -Value @(
            '## src/Starcross.Stack/Stacker.cs', '', '### Q-1', '', '```text',
            'SUMMARY: The stack comes out black.', 'METHOD: Do', 'ACTUAL: every value is NaN', '```')
        Invoke-Triage
        Get-Row 1 | Should Match '\| Do \| The stack comes out black\. \|'
    }

    It 'reads the findings of every day when no report is named' {
        New-Item -ItemType Directory -Path (Join-Path $dir 'data') -Force | Out-Null
        foreach ($day in @(@('2026-01-01', 1), @('2026-01-02', 2))) {
            $report = Join-Path $dir "data\Qwen_Findings_$($day[0]).md"
            Add-Report $day[1] 'src/Starcross.Stack/Stacker.cs' 'a'
        }
        & $script -DataRoot (Join-Path $dir 'data') -IndexPath $index | Out-Null
        Get-Row 1 | Should Match '\| 2026-01-01:3-11 \|'
        Get-Row 2 | Should Match '\| 2026-01-02:3-11 \|'
    }

    It 'cuts a long gist and keeps a pipe from breaking the table' {
        Add-Report 1 'src/Starcross.Stack/Stacker.cs' ('a || b ' + ('word ' * 60))
        Invoke-Triage
        $cells = (Get-Row 1) -split '(?<!\\)\|'
        $cells.Count | Should Be 11
        ($cells[5].Trim().Length -le 110) | Should Be $true
    }

    It 'keeps the index in <DataRoot>\Qwen_Triage.md by default, with the data folder taken from the repository name' {
        $lab = Join-Path $dir 'lab'
        New-Item -ItemType Directory -Path (Join-Path $lab 'scripts'), (Join-Path $lab 'data\myproject') -Force | Out-Null
        Copy-Item $script (Join-Path $lab 'scripts\qwen-triage.ps1')
        Copy-Item (Join-Path $PSScriptRoot 'lab-paths.ps1') (Join-Path $lab 'scripts\lab-paths.ps1')
        $report = Join-Path $lab 'data\myproject\Qwen_Findings_2026-01-01.md'
        Add-Report 1 'src/A.cs' 'a'
        & (Join-Path $lab 'scripts\qwen-triage.ps1') -RepoRoot 'C:\Work\MyProject' | Out-Null
        (Join-Path $lab 'data\myproject\Qwen_Triage.md') | Should Exist
    }

    It 'asks for -DataRoot or -RepoRoot when a default location is needed and neither is given' {
        { & $script -ReportPath $report } | Should Throw 'DataRoot'
    }
}
