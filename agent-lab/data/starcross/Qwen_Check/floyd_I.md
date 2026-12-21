## Q-162
VERDICT: NOT REAL
FIXED: none
REASON: ImageFrame accepts only 1 or 3 channels and FitsReader refuses any other plane count with ImageFileException (UnsupportedLayout), which Load turns into a PanelReadException and a Failed report; a 4-channel panel never reaches StarDetector.

## Q-171
VERDICT: REAL
FIXED: 82e7d83e
REASON: AllRejected was true with one rejected and one failed light, so the CLI said every light was left out. It now needs Failed == 0; the CLI then reports the failed light through Succeeded.

## Q-174
VERDICT: REAL
FIXED: 213b0677
REASON: A saved Skipped record counts as current, so the plan said "the saved sharpened image is current" with no image on disk. The stage reason now says the saved result is a skip.

## Q-175
VERDICT: REAL
FIXED: 0babe918
REASON: Describe formatted the FWHM with the current culture; it now uses the invariant culture like the sibling stages.

## Q-178
VERDICT: REAL
FIXED: 31768e87
REASON: Catalog was not in MosaicOptions.Fingerprint, so importing or changing the star catalog reused the old mosaic. The fingerprint now carries a content hash of the catalog (new StarCatalog.Fingerprint) and the version is mosaic-2.

## Q-179
VERDICT: REAL
FIXED: bebcd3e0
REASON: DenoiseManifest.Load accepted a record with null Noise entries or a null Channel, then Describe threw NullReferenceException. Load now treats an incomplete record as no record, so the result is made again.

## Q-180
VERDICT: REAL
FIXED: 03366a8a
REASON: StageCheck.AnyFile threw on an unreadable stage folder and aborted planning. It now treats such a folder as holding no saved result (shared by all 13 callers).

## Q-181
VERDICT: NOT REAL
FIXED: none
REASON: The stack stage runs before color in the same run, so a missing stack at color time means the user started at color with no stack or an earlier stage failed; a failure saying "Run stacking first" is the correct, actionable result, and Skipped would show the step as done.

## Q-182
VERDICT: REAL
FIXED: 213b0677
REASON: Same wrong plan reason as Q-174 for the wavelet stage, with a saved "already stretched" skip; fixed in the same commit.

## Q-183
VERDICT: NOT REAL
FIXED: none
REASON: Sharpen and wavelet deliberately map a skip to StageState.Reused; StageState.Skipped means "left out of the run" and would show the step as not done in StepStatesFromReport and drop its warnings in WarningsViewModel. Only the wording of the report line is odd.

## Q-184
VERDICT: REAL
FIXED: c099768e
REASON: A record without Warnings deserialized with a null list and crashed reuse. SharpenManifest.Load now gives an empty list, and treats a record missing Image, OptionsFingerprint or ImageFileName as no record.
OTHER: WaveletManifest.Load had the same defect and is fixed in the same commit.

## Q-185
VERDICT: NOT REAL
FIXED: none
REASON: SolvedPlacement.PixelMatrix already builds the matrix from CDELT and CROTA2 (HeaderWcsTests covers CROTA2); the report read an older version of the code.

## Q-186
VERDICT: NOT REAL
FIXED: none
REASON: A non-numeric string in a long field makes System.Text.Json throw JsonException, which Load catches. A test with "10 MB" and "yesterday" returned null, so the mosaic is rebuilt; the test was dropped as it exposed no bug.

## Q-187
VERDICT: DUPLICATE
FIXED: 31768e87
REASON: Same cause as Q-178 (catalog missing from the settings fingerprint); the catalog A to catalog B case is covered by the same fix and its test.

## Q-190
VERDICT: NOT REAL
FIXED: none
REASON: The user has made the manifest read-only, so the write is refused and the run is reported as failed with the error. The deleted image does not mislead: Plan requires the image file for a non-skipped record, so the next run rebuilds.

## Q-191
VERDICT: NOT REAL
FIXED: none
REASON: new StreamWriter(stream) writes UTF-8 without a BOM in .NET, so the manifest has no preamble.
