## Q-202
VERDICT: NOT REAL
FIXED: none
REASON: A sealed record's Equals(CurveAdjustment?) is used by the synthesized Equals(object) and the base override, so curves with different points are unequal through object equality and the default comparer; a probe test confirmed it.

## Q-203
VERDICT: NOT REAL
FIXED: none
REASON: float.GetHashCode (used by the record's hash) gives -0 and 0 the same hash, so equal curves share a hash code; a probe test confirmed it.

## Q-205
VERDICT: NOT REAL
FIXED: none
REASON: For Width = 2w+1 the target pixel is w - 0.5, so shiftX = 0.5 and the new center is PixelToSky(w + 0.5), which puts the binned center sky at w - 0.5; the sign is correct (moving the reference point by +0.5 moves the sky by -0.5).

## Q-206
VERDICT: NOT REAL
FIXED: none
REASON: SG-7.12 says numbers shown in the window use the user's regional format including digit grouping, so "1.234" in de-DE is intended.

## Q-209
VERDICT: NOT REAL
FIXED: none
REASON: ImageFrame holds a byte[] and 3 x 196,000,000 x 4 bytes exceeds the largest .NET byte array, so this frame cannot exist whichever arithmetic is used; the user gets a failure either way, and no fast test can show a different outcome.

## Q-210
VERDICT: NOT REAL
FIXED: none
REASON: The input needs the user to hand-edit the project file between repair and undo; the fallback removes the recorded pattern, which is the intended behavior for a project that was changed outside the app.

## Q-211
VERDICT: REAL
FIXED: bef145ba
REASON: The record was popped before the save and lost when the save failed; it is now removed only after a successful save, so a later undo restores the warning.

## Q-212
VERDICT: REAL
FIXED: bef145ba
REASON: Redo superseded only the original message instance; it now also supersedes a message with the same repair kind and subjects that a run raised in the meantime.

## Q-148
VERDICT: NOT REAL
FIXED: none
REASON: File.Delete does not throw when the file does not exist (only when the directory is missing, and it is created just before), so a first Retain works.

## Q-149
VERDICT: NOT REAL
FIXED: none
REASON: Last-write time is the app's convention for telling that a frame changed (as in Stamp); replacing a file and keeping its timestamp is outside what the app detects anywhere.

## Q-172
VERDICT: REAL
FIXED: 25ab9bd9
REASON: Channels loads and measures the whole image but bypassed activity.During, so the status dot allowed a processor switch mid-call; it is now counted like the other calls.

## Q-173
VERDICT: REAL
FIXED: 25ab9bd9
REASON: The resolver path rebuilt each row with the bare constructor, dropping IsDefaultFolder, CanSelect and Detail; a new StorageProjectItem.Renamed keeps them.

## Q-192
VERDICT: REAL
FIXED: 25ab9bd9
REASON: RefreshAsync loaded the manifest only when it had a sky, so a failed solve left the old "import a catalog" reason on screen; it now loads any updated manifest.
OTHER: none

## Q-193
VERDICT: REAL
FIXED: 25ab9bd9
REASON: LoadManifest compared detections including RA/Dec, which the sky projection fills in, so the selection was dropped; the comparison now ignores RA and Dec.

## Q-194
VERDICT: NOT REAL
FIXED: none
REASON: Path.GetFullPath does not throw for a colon or a long path on .NET (tested: "C:\Data:backup" gives a normal UserDataException); only an embedded NUL character throws ArgumentException, which a user cannot type.

## Q-207
VERDICT: NOT REAL
FIXED: none
REASON: The SDK always emits AssemblyInformationalVersion (default 1.0.0) even with no Version set, so the version is not empty; AboutTests requires the pattern.

## Q-213
VERDICT: REAL
FIXED: 25ab9bd9
REASON: A frame with only a camera clock was stamped as UTC next to frames with true UTC; PlaybackTimes now puts all frames on the clock scale (via NightResolver.LocalTimeOf) when any frame has only a clock.
