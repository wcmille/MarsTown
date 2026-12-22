# Run: powershell -NoProfile -Command "Invoke-Pester agent-lab/scripts/log-quota.Tests.ps1"  (Pester 3)
$script = Join-Path $PSScriptRoot 'log-quota.ps1'

Describe 'log-quota' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("quota-test-" + [guid]::NewGuid())
        $csv = Join-Path $dir 'nested\quota.csv'
    }
    AfterEach { Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue }

    It 'creates the file and folder with a header and one row' {
        & $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 151177 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:05:00-06:00')
        $lines = Get-Content $csv
        $lines.Count | Should Be 2
        $lines[0] | Should Be 'timestamp,hourly_quota_percent,weekly_quota_percent,context_tokens,comments'
        $lines[1] | Should Be '2026-12-15T21:05:00-06:00,6,27,151177,'
    }

    It 'appends a row without repeating the header' {
        & $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 100 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:05:00-06:00')
        & $script -FiveHourPercent 9 -WeeklyPercent 28 -ContextTokens 200 -Path $csv -Now ([datetimeoffset]'2026-12-16T02:05:00-06:00')
        $lines = Get-Content $csv
        $lines.Count | Should Be 3
        $lines[2] | Should Be '2026-12-16T02:05:00-06:00,9,28,200,'
    }

    It 'writes numbers the same way in any culture' {
        $old = [Threading.Thread]::CurrentThread.CurrentCulture
        try {
            [Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]'fr-FR'
            & $script -FiveHourPercent 6.5 -WeeklyPercent 27.25 -ContextTokens 151177 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:05:00-06:00')
        } finally { [Threading.Thread]::CurrentThread.CurrentCulture = $old }
        (Get-Content $csv)[1] | Should Be '2026-12-15T21:05:00-06:00,6.5,27.25,151177,'
    }

    It 'adds the header to an existing empty file' {
        New-Item -ItemType Directory -Path (Split-Path $csv) -Force | Out-Null
        New-Item -ItemType File -Path $csv | Out-Null
        & $script -FiveHourPercent 1 -WeeklyPercent 2 -ContextTokens 3 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:05:00-06:00')
        (Get-Content $csv)[0] | Should Be 'timestamp,hourly_quota_percent,weekly_quota_percent,context_tokens,comments'
    }
}

Describe 'log-quota default path' {
    It 'is quota.csv in -DataRoot' {
        $shown = & $script -FiveHourPercent 1 -WeeklyPercent 2 -ContextTokens 3 -DataRoot 'E:\mine' -ShowPath
        $shown | Should Be 'E:\mine\quota.csv'
    }

    It 'is quota.csv in data/<repository name in lower case> of the lab when only -RepoRoot is given' {
        $shown = & $script -FiveHourPercent 1 -WeeklyPercent 2 -ContextTokens 3 -RepoRoot 'C:\Work\Starcross' -ShowPath
        $shown | Should Be (Join-Path (Split-Path -Parent $PSScriptRoot) 'data\starcross\quota.csv')
    }

    It 'asks for -Path, -DataRoot or -RepoRoot rather than guessing' {
        { & $script -FiveHourPercent 1 -WeeklyPercent 2 -ContextTokens 3 -ShowPath } | Should Throw 'DataRoot'
    }
}
Describe 'log-quota comments' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("quota-test-" + [guid]::NewGuid())
        $csv = Join-Path $dir 'quota.csv'
        $now = [datetimeoffset]'2026-12-15T21:05:00-06:00'
    }
    AfterEach { Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue }

    It 'writes the comment as the last column' {
        & $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 100 -Comment 'before Wright survey' -Path $csv -Now $now
        (Get-Content $csv)[1] | Should Be '2026-12-15T21:05:00-06:00,6,27,100,before Wright survey'
    }

    It 'quotes a comment that holds commas or quotes' {
        & $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 100 -Comment 'A, B and "C"' -Path $csv -Now $now
        (Get-Content $csv)[1] | Should Be '2026-12-15T21:05:00-06:00,6,27,100,"A, B and ""C"""'
        ((Import-Csv $csv)[0]).comments | Should Be 'A, B and "C"'
    }

    It 'keeps a comment with a line break on one line' {
        & $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 100 -Comment "one`r`ntwo" -Path $csv -Now $now
        (Get-Content $csv).Count | Should Be 2
        ((Import-Csv $csv)[0]).comments | Should Be 'one two'
    }

    It 'upgrades an older file that has no comments column' {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        Set-Content $csv -Value @('timestamp,hourly_quota_percent,weekly_quota_percent,context_tokens', '2026-12-15T20:56:17-06:00,6,27,151177') -Encoding ASCII
        & $script -FiveHourPercent 9 -WeeklyPercent 28 -ContextTokens 200 -Comment 'after' -Path $csv -Now $now
        $lines = Get-Content $csv
        $lines.Count | Should Be 3
        $lines[0] | Should Be 'timestamp,hourly_quota_percent,weekly_quota_percent,context_tokens,comments'
        $lines[1] | Should Be '2026-12-15T20:56:17-06:00,6,27,151177,'
        $lines[2] | Should Be '2026-12-15T21:05:00-06:00,9,28,200,after'
    }
}

Describe 'log-quota when the file is locked' {
    BeforeEach {
        $dir = Join-Path ([IO.Path]::GetTempPath()) ("quota-test-" + [guid]::NewGuid())
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        $csv = Join-Path $dir 'quota.csv'
        $pending = Join-Path $dir 'quota.pending.csv'
        $header = 'timestamp,hourly_quota_percent,weekly_quota_percent,context_tokens,comments'
        Set-Content $csv -Value @($header, '2026-12-15T20:00:00-06:00,1,2,3,first') -Encoding ASCII
    }
    AfterEach { Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue }

    It 'appends to the pending file, exits 0 and warns once' {
        $lock = New-Object IO.FileStream($csv, 'Open', 'ReadWrite', 'None')
        try {
            $out = @(& $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 100 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:05:00-06:00') -RetryDelayMilliseconds 10 -WarningAction SilentlyContinue)
        } finally { $lock.Dispose() }
        $out.Count | Should Be 0
        @(Get-Content $pending) -contains '2026-12-15T21:05:00-06:00,6,27,100,' | Should Be $true
        (Get-Content $csv).Count | Should Be 2
    }

    It 'sends the notice to the warning stream, not the output stream' {
        $lock = New-Object IO.FileStream($csv, 'Open', 'ReadWrite', 'None')
        try {
            $out = @(& $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 100 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:05:00-06:00') -RetryDelayMilliseconds 10 -WarningVariable warned -WarningAction SilentlyContinue)
        } finally { $lock.Dispose() }
        $out.Count | Should Be 0
        @($warned).Count | Should Be 1
        "$($warned[0])" | Should Match 'quota\.pending\.csv'
    }

    It 'retries and writes the main file when the lock is released in time' {
        $lock = New-Object IO.FileStream($csv, 'Open', 'ReadWrite', 'None')
        $timer = New-Object Timers.Timer 150
        $timer.AutoReset = $false
        $null = Register-ObjectEvent $timer Elapsed -Action { $Event.MessageData.Dispose() } -MessageData $lock
        $timer.Start()
        try {
            & $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 100 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:05:00-06:00') -RetryCount 20 -RetryDelayMilliseconds 100
        } finally { $lock.Dispose(); Get-EventSubscriber | Unregister-Event -ErrorAction SilentlyContinue }
        (Get-Content $csv).Count | Should Be 3
        Test-Path $pending | Should Be $false
    }

    It 'moves the pending rows into the main file in time order before the new row' {
        $lock = New-Object IO.FileStream($csv, 'Open', 'ReadWrite', 'None')
        try {
            & $script -FiveHourPercent 8 -WeeklyPercent 28 -ContextTokens 300 -Comment 'b, late' -Path $csv -Now ([datetimeoffset]'2026-12-15T22:00:00-06:00') -RetryDelayMilliseconds 10 | Out-Null
            & $script -FiveHourPercent 6 -WeeklyPercent 27 -ContextTokens 200 -Path $csv -Now ([datetimeoffset]'2026-12-15T21:00:00-06:00') -RetryDelayMilliseconds 10 | Out-Null
        } finally { $lock.Dispose() }
        & $script -FiveHourPercent 9 -WeeklyPercent 29 -ContextTokens 400 -Path $csv -Now ([datetimeoffset]'2026-12-15T23:00:00-06:00')
        $lines = Get-Content $csv
        $lines.Count | Should Be 5
        $lines[2] | Should Be '2026-12-15T21:00:00-06:00,6,27,200,'
        $lines[3] | Should Be '2026-12-15T22:00:00-06:00,8,28,300,"b, late"'
        $lines[4] | Should Be '2026-12-15T23:00:00-06:00,9,29,400,'
        Test-Path $pending | Should Be $false
    }
}
