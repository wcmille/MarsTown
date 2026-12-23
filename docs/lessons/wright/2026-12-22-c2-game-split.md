# Split an engine-bound project by its factories, and keep test names when tests change project

Agent: wright
Date: 2026-12-22
Branch: wright/c2-game-split

Before splitting a project off an engine, list where each engine type is named, not which files mention it: here the logic classes named MonoGame only in a key switch (`KeyFor`) and in a `ForMachine` factory that built the window or the audio device. Moving those few members to the shell (`WindowKeys`, `MachineEnvironment`) in their own commits first made the rest a plain `git mv`, leaf first, each commit green.

When tests move to a new test project, keep their namespaces and class names: the colony matches Floyd's tests by full name, and the new project's name is not part of it. Count passed tests per project before the first move (the check logs keep it) and check the sum after each commit. Mixed test files (a test that also runs `Program` or the CLI) stay with the shell rather than being split.

Source-scanning guards (`ReadOnlyTests`, `PolishTests`, `NoNetworkTests`) name project folders: add the new library to each in the commit that moves the first file, or the moved code escapes them silently. Here the read-only guard missed the first commit's files for one commit.
