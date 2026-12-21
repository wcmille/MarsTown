# Run: powershell -NoProfile -Command "Invoke-Pester tools/check.Tests.ps1"  (Pester 3)
$script = Join-Path $PSScriptRoot 'check.ps1'

Describe 'check when a step fails' {
    It 'prints the compile errors, not only the path of the log' {
        $root = Join-Path ([IO.Path]::GetTempPath()) ("check-test-" + [guid]::NewGuid())
        New-Item -ItemType Directory -Path (Join-Path $root 'tools') -Force | Out-Null
        Copy-Item $script (Join-Path $root 'tools\check.ps1')
        Set-Content (Join-Path $root 'X.sln') ''
        # First on the PATH, so this stands in for dotnet.
        Set-Content (Join-Path $root 'dotnet.cmd') '@echo off', 'if not "%1"=="build" exit /b 0',
            'echo A.cs(8,17): error CS9176: no target type [X.csproj]', 'echo A.cs(8,17): error CS9176: no target type [X.csproj]', 'exit /b 1'
        $path = $env:PATH
        try {
            $env:PATH = "$root;$path"
            $said = (& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\check.ps1')) -join "`n"
            $LASTEXITCODE | Should Be 1
            @([regex]::Matches($said, 'error CS9176: no target type')).Count | Should Be 1
        } finally { $env:PATH = $path; Remove-Item $root -Recurse -Force }
    }
}
