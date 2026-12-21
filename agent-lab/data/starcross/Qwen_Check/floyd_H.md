## Q-120
VERDICT: REAL
FIXED: a830b5aa
REASON: With changed correction settings AlreadyDebayered returned null, so the light fell back to the uncorrected file with no Correction and nothing restored it. A debayered record made from an unsaved correction now still gives the light its Correction, so the restore runs first.

## Q-122
VERDICT: REAL
FIXED: e73b02d1
REASON: The excluded count was taken over the whole project's frames of the type, so every master of that type printed the same number. It now counts only excluded frames in the master's own folders.

## Q-159
VERDICT: NOT REAL
FIXED: none
REASON: The throw is a deliberate guard against a path that escapes the volume root; the app never writes a rooted RelativePath, so only a hand-edited row reaches it.

## Q-160
VERDICT: NOT REAL
FIXED: none
REASON: The serial fallback is an intended fallback for drives with no GUID; a reformatted or cloned drive is a different volume by design, and a same-serial clash needs a contrived setup.

## Q-161
VERDICT: NOT REAL
FIXED: none
REASON: Windows does not give one volume two drive letters through a directory symlink (mklink /D E: is not valid); subst or mapped aliases are not a real user path here.

## Q-195
VERDICT: REAL
FIXED: 45312158
REASON: Split('x') rejected the multiplication sign the app itself shows (2×2) and parts with spaces. The sign is now read as x and the parts are trimmed.

## Q-196
VERDICT: REAL
FIXED: bf96fa40
REASON: With a current cosmetic record but no corrected file and no debayered file, ForDebayer gave the uncorrected light with no Correction, so IsNeeded was false. Such a light now carries its Correction (a different hole from Q-120, same code).

## Q-197
VERDICT: NOT REAL
FIXED: none
REASON: .NET on Windows 10 and later does not throw PathTooLongException from Path.GetFullPath for paths over 260 characters (only past about 32K), and the file APIs read such paths.

## Q-198
VERDICT: NOT REAL
FIXED: none
REASON: The app targets Windows, whose volumes are case-insensitive by default, so two lights differing only in case cannot normally exist.

## Q-199
VERDICT: NOT REAL
FIXED: none
REASON: Each buffer has one owner: the producer's local is returned by value and the single captured variable is disposed once by the queued write, so no two copies are ever disposed.

## Q-200
VERDICT: NOT REAL
FIXED: none
REASON: A test with the claimed input returns 2024_11_22 as expected; DateTime.AddHours does not truncate to minutes on this runtime.

## Q-201
VERDICT: REAL
FIXED: 58e1be03
REASON: No OverflowException on this runtime, but a NaN longitude gave no shift at all (night 2024_11_23 instead of 2024_11_22). A non-finite longitude is now treated as none.

## Q-204
VERDICT: NOT REAL
FIXED: none
REASON: A mapped drive letter has a real measurable free space, so refusing a run that truly lacks room is correct; the UNC case is the unmeasurable one.

## Q-208
VERDICT: NOT REAL
FIXED: none
REASON: string.Create(IFormatProvider, interpolated string) binds to the handler overload that formats with the given provider; a de-DE test gives "3.5 GB".
