## Q-167
VERDICT: REAL
FIXED: 1bc64030
REASON: DiskUsageFormatter returned an empty number when a size rounded to 1024 or more at the last unit (PB), so the cell read " PB"; it now keeps the whole number of the last unit.

## Q-168
VERDICT: NOT REAL
FIXED: none
REASON: Binning is a pair shown as "X×Y", matching the catalog's Binning column (SQL needs both axes); a one-axis record is not produced by ingest, and the cell agrees with the column's filter list and sort.

## Q-169
VERDICT: NOT REAL
FIXED: none
REASON: By design numbers follow the region (SG-7.12) while words follow the UI language (Labels.Text uses CurrentUICulture everywhere); Yes/No words are not region text.

## Q-141
VERDICT: REAL
FIXED: 3fd01f4e
REASON: The SelectAll setter set _includeBlanks last with no final sync, leaving the box indeterminate; it now syncs after ticking.

## Q-142
VERDICT: NOT REAL
FIXED: none
REASON: FrameValueText.Count uses long.ToString(culture) with no digit grouping, so the table shows "1234" in de-DE as well; the filter list and the table agree.

## Q-177
VERDICT: REAL
FIXED: 734b63df
REASON: HeaderAutomationName appended a hardcoded English ", filtered"; it now comes from the Labels resource (DatabaseViewer_HeaderFiltered).

## Q-170
VERDICT: NOT REAL
FIXED: none
REASON: Only a hand-edited or legacy folder recording "Unknown" triggers it, and the box visibly shows "Unknown" for the user to overwrite; nothing is saved wrongly.

## Q-163
VERDICT: NOT REAL
FIXED: none
REASON: HttpKnownAsteroidDownloader already catches HttpRequestException and rethrows KnownAsteroidDataException, which the view model shows (the store tests cover "offline" and "timeout").

## Q-164
VERDICT: NOT REAL
FIXED: none
REASON: FileNotFoundException derives from IOException (not FileLoadException), so Import's IsUnreadable filter wraps it in KnownAsteroidDataException.

## Q-176
VERDICT: NOT REAL
FIXED: none
REASON: The only implementation (ProjectService) and the test fakes all implement SetMosaic, so the empty default is never reached; it is a latent hazard, not a user-visible fault.

## Q-188
VERDICT: REAL
FIXED: 9d14738b
REASON: Records without a light's source path fall back to the bare file name, giving an empty folder and "used by 2 lights in "; an empty folder now omits the "in" phrase.
OTHER: MastersUsed gained an internal Build(applied, built) overload so it can be tested without a calibration run (no behavior change).

## Q-189
VERDICT: NOT REAL
FIXED: none
REASON: The manifest holds one entry per output file, so two bias masters with the same path only arise from a hand-edited calibration.json.

## Q-143
VERDICT: NOT REAL
FIXED: none
REASON: The state needs a project folder that cannot be created; the sibling export lambdas (EnsureStretchedAsync, PictureSize) throw the same StretchException there, so title-only metadata would not make the export work.
