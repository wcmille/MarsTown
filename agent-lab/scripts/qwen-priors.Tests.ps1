# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/qwen-priors.Tests.ps1"  (Pester 3)
$script = Join-Path $PSScriptRoot 'qwen-priors.ps1'

function New-Triage {
    $path = Join-Path ([IO.Path]::GetTempPath()) ("tr-" + [guid]::NewGuid().ToString('N') + '.md')
    Set-Content $path -Encoding utf8 -Value @'
# Qwen triage

| Q | Pri | Source file | Method | Gist | Report lines | Status | Commit | Note |
|---|---|---|---|---|---|---|---|---|
| 1 | 1 | src/Starcross.Cli/A.cs | M | gist | 2026-12-19:1-2 | fixed | abc | |
| 98 | 1 | src/Starcross.Cli/B.cs | M | gist | 2026-12-20:1-2 | fixed | abc | |
| 99 | 1 | src/Starcross.Cli/C.cs | M | gist | 2026-12-20:1-2 | false | | |
| 100 | 2 | src/Starcross.Mosaic/D.cs | M | gist | 2026-12-20:1-2 | false | | |
| 101 | 2 | src/Starcross.Mosaic/E.cs | M | gist | 2026-12-20:1-2 | duplicate | | |
| 102 | 3 | src/Starcross.Mosaic/F.cs | M | gist | 2026-12-20:1-2 | unchecked | | |
'@
    $path
}

Describe 'qwen-priors' {
    It 'counts real and not-real by area from the first question number on' {
        $tr = New-Triage
        $out = $tr + '.out.md'
        & $script -Triage $tr -From 98 -Out $out
        $text = Get-Content $out -Raw
        $text | Should Match '\| Starcross\.Cli \| 2 \| 1 \| 50% \|'
        $text | Should Match '\| Starcross\.Mosaic \| 1 \| 0 \| 0% \|'
        Remove-Item $tr, $out -Force
    }

    It 'counts by priority and leaves out duplicates and unchecked reports' {
        $tr = New-Triage
        $out = $tr + '.out.md'
        & $script -Triage $tr -From 98 -Out $out
        $text = Get-Content $out -Raw
        $text | Should Match '\| 1 \| 2 \| 1 \| 50% \|'
        $text | Should Match '\| 2 \| 1 \| 0 \| 0% \|'
        $text | Should Not Match '\| 3 \|'
        Remove-Item $tr, $out -Force
    }

    It 'reads <DataRoot>\Qwen_Triage.md when -Triage is left out, and needs -DataRoot or -RepoRoot then' {
        $tr = New-Triage
        $data = Join-Path ([IO.Path]::GetTempPath()) ("data-" + [guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $data | Out-Null
        Move-Item $tr (Join-Path $data 'Qwen_Triage.md')
        $out = Join-Path $data 'out.md'
        & $script -DataRoot $data -From 98 -Out $out
        Get-Content $out -Raw | Should Match '\| Starcross\.Cli \| 2 \| 1 \| 50% \|'
        { & $script -From 98 -Out $out } | Should Throw 'DataRoot'
        Remove-Item $data -Recurse -Force
    }
}
