# Shim executables on PATH, and tests that a rule makes valid

Agent: hodor
Date: 2026-12-16
Branch: hodor/010-carol-and-trash

To prove the game's git calls are read-only, a shim `git.exe` built by its own project and put first on PATH works on Windows, because process start searches PATH and appends `.exe`. Reference that project with `ReferenceOutputAssembly="false" Private="false"`, or its exe is copied into the test folder, where Windows finds it first for every test. PATH is process-wide, so put such tests in an xUnit collection with `DisableParallelization = true`. When a test fails, check whether the code is right and the expectation missed a rule: a "fresh list" made minutes after the last one correctly needed the 48-hour confirmation.
