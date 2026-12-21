$script = Join-Path $PSScriptRoot 'qwen-compare.ps1'

function New-Fixture {
    $dir = Join-Path ([IO.Path]::GetTempPath()) ("qc-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    Set-Content (Join-Path $dir 'qwen.md') -Encoding utf8 -Value @'
# Qwen

## Q-1

FILE: src/A.cs
VERDICT: REAL
REASON: qwen says a

## Q-2

FILE: src/B.cs
VERDICT: REAL
REASON: qwen says b

## Q-3

FILE: src/C.cs
VERDICT: NOT REAL
REASON: qwen says c
'@
    Set-Content (Join-Path $dir 'floyd_A.md') -Encoding utf8 -Value @'
## Q-1
VERDICT: REAL
FIXED: abc1234
REASON: floyd says a

## Q-2
VERDICT: NOT REAL
FIXED: none
REASON: floyd says b

## Q-9
VERDICT: REAL
FIXED: def5678
REASON: floyd only
'@
    $dir
}

Describe 'qwen-compare' {
    It 'puts Summary first and All compared reports second' {
        $dir = New-Fixture
        $out = Join-Path $dir 'report.md'
        & $script -Qwen (Join-Path $dir 'qwen.md') -FloydFolder $dir -Out $out
        $headings = Get-Content $out | Where-Object { $_ -match '^## ' }
        $headings[0] | Should Be '## Summary'
        $headings[1] | Should Be '## All compared reports'
        Remove-Item $dir -Recurse -Force
    }

    It 'counts agreement and lists the disagreement' {
        $dir = New-Fixture
        $out = Join-Path $dir 'report.md'
        & $script -Qwen (Join-Path $dir 'qwen.md') -FloydFolder $dir -Out $out
        $text = Get-Content $out -Raw
        $text | Should Match 'Both have checked 2; they agree on 1 and disagree on 1'
        $text | Should Match '### Q-2'
        $text | Should Match '\| Q-1 \| src/A.cs \| REAL \| REAL \| abc1234 \|'
        Remove-Item $dir -Recurse -Force
    }

    It 'lists reports only Floyd has checked' {
        $dir = New-Fixture
        $out = Join-Path $dir 'report.md'
        & $script -Qwen (Join-Path $dir 'qwen.md') -FloydFolder $dir -Out $out
        (Get-Content $out -Raw) | Should Match 'Checked by Floyd only[\s\S]*Q-9'
        Remove-Item $dir -Recurse -Force
    }
}

Describe 'qwen-compare analysis' {
    It 'puts the short analysis after the summary and the full one after the table' {
        $dir = New-Fixture
        $out = Join-Path $dir 'report.md'
        Set-Content (Join-Path $dir 'short.md') -Encoding utf8 -Value 'SHORT TEXT'
        Set-Content (Join-Path $dir 'full.md') -Encoding utf8 -Value 'FULL TEXT'
        & $script -Qwen (Join-Path $dir 'qwen.md') -FloydFolder $dir -Out $out -AnalysisShort (Join-Path $dir 'short.md') -AnalysisFull (Join-Path $dir 'full.md')
        $text = Get-Content $out -Raw
        $text.IndexOf('## Summary') | Should BeLessThan $text.IndexOf('SHORT TEXT')
        $text.IndexOf('SHORT TEXT') | Should BeLessThan $text.IndexOf('## All compared reports')
        $text.IndexOf('## All compared reports') | Should BeLessThan $text.IndexOf('FULL TEXT')
        $text.IndexOf('FULL TEXT') | Should BeLessThan $text.IndexOf('## Disagreements')
        Remove-Item $dir -Recurse -Force
    }
}

Describe 'qwen-compare priors' {
    It 'puts the priors section after the full analysis and before the disagreements' {
        $dir = New-Fixture
        $out = Join-Path $dir 'report.md'
        Set-Content (Join-Path $dir 'full.md') -Encoding utf8 -Value 'FULL TEXT'
        Set-Content (Join-Path $dir 'priors.md') -Encoding utf8 -Value 'PRIORS TEXT'
        & $script -Qwen (Join-Path $dir 'qwen.md') -FloydFolder $dir -Out $out -AnalysisFull (Join-Path $dir 'full.md') -Priors (Join-Path $dir 'priors.md')
        $text = Get-Content $out -Raw
        $text.IndexOf('FULL TEXT') | Should BeLessThan $text.IndexOf('## Rates by area and priority')
        $text.IndexOf('PRIORS TEXT') | Should BeLessThan $text.IndexOf('## Disagreements')
        Remove-Item $dir -Recurse -Force
    }
}
