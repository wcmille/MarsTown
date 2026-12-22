# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/lab-paths.Tests.ps1"  (Pester 3)
. (Join-Path $PSScriptRoot 'lab-paths.ps1')

Describe 'Resolve-DataRoot' {
    It 'maps a repository to data/<leaf name in lower case> in the lab' {
        Resolve-DataRoot -RepoRoot 'C:\Work\Starcross' -LabRoot 'D:\agent-lab' | Should Be 'D:\agent-lab\data\starcross'
    }
    It 'ignores a trailing slash on the repository' {
        Resolve-DataRoot -RepoRoot 'C:\Work\MarsTown\' -LabRoot 'D:\agent-lab' | Should Be 'D:\agent-lab\data\marstown'
    }
    It 'takes an explicit data folder over the repository name' {
        Resolve-DataRoot -RepoRoot 'C:\Work\Starcross' -DataRoot 'E:\mine' -LabRoot 'D:\agent-lab' | Should Be 'E:\mine'
    }
    It 'works from -DataRoot alone, and throws when given neither' {
        Resolve-DataRoot -DataRoot 'E:\mine' -LabRoot 'D:\agent-lab' | Should Be 'E:\mine'
        { Resolve-DataRoot -LabRoot 'D:\agent-lab' } | Should Throw 'DataRoot'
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
