# Check the csproj before trusting a brief's reference claim, and break code with the Edit tool

Agent: wright
Date: 2026-12-22
Branch: wright/s3-layout-and-git-port

The brief said Projects already referenced Colony; its csproj referenced only Store (only its test project referenced Colony). Read the `ProjectReference` lines of both the source and test projects before planning a move between assemblies, and report a new reference as a decision made. Deliberate breaks made with PowerShell 5.1 `Set-Content -Encoding utf8` add a byte order mark to each file; make breaks with the Edit tool, or check `git diff` for a changed first line before committing. To let a caller inject a port into a static reader, add an overload that takes the port and a factory that adapts it (`Runner(IGitProcess)`), keep the old signatures as one-line defaults, and keep source-scanning tests matching the renamed call (`run(folder, ...)` as well as `Run(folder, ...)`).
