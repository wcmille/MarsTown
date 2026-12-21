## Q-98
VERDICT: REAL
FIXED: 755103e4
REASON: ACalibrationFileTheGroupDoesNotUseIsRefusedAsARemovalFromThatGroup failed (exit 0, expected 2): an unused flat F002 was saved as a removal for group L001. Now refused with "is not a calibration of the group".

## Q-99
VERDICT: REAL
FIXED: 755103e4
REASON: ALightAlreadyRemovedFromTheProjectIsStillNotRemovedFromAGroup failed (exit 0, expected 2): the light check used only current frames. It now uses Names(), which includes removed files' frame IDs. Fixed in the same commit as Q-98.

## Q-100
VERDICT: NOT REAL
FIXED: none
REASON: The expected behavior cannot come from FolderPaths.Canonical, which resolves a link only at the named folder itself, not a link in an ancestor such as the junction C:\astro. Files are matched by the path the user added them under everywhere (Resolve does the same), so an alias path is consistently unmatched. At most an enhancement.

## Q-101
VERDICT: NOT REAL
FIXED: none
REASON: Ignoring temperature or offset for a group in advance is the pinned behavior: ProjectOverrideCliTests.AMarkIsIgnoredForOneGroup ignores temperature for L001 with no warning showing and expects the group's two lights saved.

## Q-112
VERDICT: NOT REAL
FIXED: none
REASON: The memory line is always in GB by design (no TB unit exists); 2048.0 GB is correct and clear, only unusual on a 2 TiB host. Cosmetic.

## Q-113
VERDICT: NOT REAL
FIXED: none
REASON: StageInputs.ChooseReference matches by file name or stem (LightNames.Matches) and the corrected file keeps the light's stem (CosmeticPaths.OutputFile: name + ".fits"), so "shot1.fit" still finds the corrected input; the fallback is not reached for that case.

## Q-114
VERDICT: NOT REAL
FIXED: none
REASON: IsOneOf (Program.SettingsSupport.cs:39) compares with StringComparer.OrdinalIgnoreCase, so "Lanczos3" is accepted.

## Q-138
VERDICT: NOT REAL
FIXED: none
REASON: System.IO.FileNotFoundException derives from IOException, so the existing catch filter in TryPrepareProjectStage already handles it.
