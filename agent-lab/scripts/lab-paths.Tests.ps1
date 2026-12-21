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
