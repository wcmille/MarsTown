# Quickstart: Center Menu

Prerequisites: the .NET 10 SDK and the local NuGet cache only (no downloads). Features 002 to 006 are built.

1. Headless logic: `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Projects.Tests`. Expect all green: `SettingsStoreTests`, `StartupResolverTests`, `ProjectDiscoveryTests`, `ProjectPathSafetyTests`, `ProvisioningPlanTests`, `ProvisioningApplyTests`, `ProvisioningRollbackTests`, `ProvisioningSafetyTests`, `EmbeddedTemplateTests`.
2. Store method: `tools/check.ps1 -Only MarsTown.Store.Tests` (`EnsureDatabaseTests`).
3. Drawing: `tools/check.ps1 -Only MarsTown.Scene.Tests` (`MenuButtonTests`, `MenuDialogTests`, `MenuNotByColorAloneTests`, `MenuOffByDefaultTests`).
4. Controller and switch: `tools/check.ps1 -Only MarsTown.Game.Tests` (`ProjectMenuControllerTests`, `ProjectSwitcherTests`, `ProgramLaunchTests`, `RenderNeverTouchesSettingsTests`). The candidate images in `tests/MarsTown.Game.Tests/Golden/candidates/` (`menu-*.png`) are skipped until promoted; no approved image in `Golden/` changes.
5. To see it: `MarsTown.bat` (no argument). With no settings file it opens the MarsTown folder. Click the square button at the bottom left (or press F2), pick a project that has `specs/` and a `.git` under `C:\GitProjects`, press OK. If the project lacks the Picard agent, tools or database, the dialog lists what will be added; press OK to add them. The map reloads and the log says "Opened project <name>." Close and start `MarsTown.bat` again: the same project opens. Delete or rename that folder and start again: the MarsTown folder opens with a note in the log.
6. The settings file: `%LOCALAPPDATA%\MarsTown\settings.json` (schema in [data-model.md](data-model.md)). Delete it to forget the project. `marstown-game --render ...` never touches it.
7. The added files are uncommitted in the project; review them with `git status` there and commit them if you want them.
