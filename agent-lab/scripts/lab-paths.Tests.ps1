# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/lab-paths.Tests.ps1"  (Pester 3)
. (Join-Path $PSScriptRoot 'lab-paths.ps1')

Describe 'Resolve-DataRoot' {
    It 'keeps a project''s results in the project: docs\agent-lab of its repository, never in the lab' {
        Resolve-DataRoot -RepoRoot 'C:\Work\Starcross' | Should Be 'C:\Work\Starcross\docs\agent-lab'
    }
    It 'ignores a trailing slash on the repository' {
        Resolve-DataRoot -RepoRoot 'C:\Work\MarsTown\' | Should Be 'C:\Work\MarsTown\docs\agent-lab'
    }
    It 'takes an explicit data folder over the repository' {
        Resolve-DataRoot -RepoRoot 'C:\Work\Starcross' -DataRoot 'E:\mine' | Should Be 'E:\mine'
    }
    It 'works from -DataRoot alone, and throws when given neither' {
        Resolve-DataRoot -DataRoot 'E:\mine' | Should Be 'E:\mine'
        { Resolve-DataRoot } | Should Throw 'DataRoot'
    }
    It 'sends a worktree''s results to the main checkout of its repository' {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("lab-paths-test-" + [guid]::NewGuid().ToString('N'))
        $main = Join-Path $dir 'Main'
        $tree = Join-Path $dir 'tree'
        New-Item -ItemType Directory -Path $main -Force | Out-Null
        try {
            git -C $main init -q 2>&1 | Out-Null
            git -C $main -c user.name=t -c user.email=t@example.invalid commit -q --allow-empty -m first 2>&1 | Out-Null
            git -C $main worktree add -q $tree 2>&1 | Out-Null
            $expected = Join-Path (Get-Item $main).FullName 'docs\agent-lab'
            Resolve-DataRoot -RepoRoot $tree | Should Be $expected
            Resolve-DataRoot -RepoRoot $main | Should Be $expected
        }
        finally { Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

Describe 'The default data folder and the model' {
    # The results are in the project now, so a committed copy is in every worktree the model is given.
    foreach ($name in 'qwen-pipeline.ps1', 'qwen-bva.ps1', 'qwen-check.ps1') {
        It "hides docs/agent-lab from the model by default in $name" {
            $ast = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot $name), [ref]$null, [ref]$null)
            $hide = $ast.ParamBlock.Parameters | Where-Object { $_.Name.VariablePath.UserPath -eq 'HidePaths' }
            $hide.DefaultValue.Extent.Text | Should Match "'docs/agent-lab/\*'"
        }
    }
}

Describe 'Get-LabProjectSettings' {
    BeforeEach {
        $data = Join-Path ([IO.Path]::GetTempPath()) ("lab-paths-test-" + [guid]::NewGuid())
        New-Item -ItemType Directory -Path $data -Force | Out-Null
    }
    AfterEach { Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue }

    It 'reads <DataRoot>\lab-project.psd1' {
        Set-Content (Join-Path $data 'lab-project.psd1') "@{ ProjectDescription = 'a tiny compiler'; ChildEnvironment = @{ NO_GPU = '1' } }"
        $settings = Get-LabProjectSettings -DataRoot $data
        $settings.ProjectDescription | Should Be 'a tiny compiler'
        $settings.ChildEnvironment.NO_GPU | Should Be '1'
    }
    It 'gives no settings when the project has no file' {
        @((Get-LabProjectSettings -DataRoot $data).Keys).Count | Should Be 0
    }
}

Describe 'Set-LabProjectDefaults' {
    It 'takes a script''s own parameter list and bound parameters as they come' {
        function Test-Script { param([int]$Count, [string]$ProjectDescription)
            @(Set-LabProjectDefaults -Settings @{ ProjectDescription = 'x' } -BoundParameters $PSBoundParameters -Parameters $MyInvocation.MyCommand.Parameters)
            $ProjectDescription
        }
        (Test-Script -Count 1) -join ',' | Should Be 'ProjectDescription,x'
        (Test-Script -ProjectDescription 'mine') -join ',' | Should Be 'mine'
    }
    It 'sets each setting the caller did not pass, and only parameters the script has' {
        $bound = @{ Count = 3 }
        $parameters = @{ Count = $null; ProjectDescription = $null }
        $applied = Set-LabProjectDefaults -Settings @{ Count = 9; ProjectDescription = 'x'; Unknown = 1 } -BoundParameters $bound -Parameters $parameters
        @($applied) -join ',' | Should Be 'ProjectDescription'
        $ProjectDescription | Should Be 'x'
        $Count | Should BeNullOrEmpty
    }
}
