## Q-110
VERDICT: NOT REAL
FIXED: none
REASON: Reuse trusts a saved output that exists and whose input fingerprints match; no stage in the pipeline verifies output bytes, and the developer's rule is that a local copy once known correct is taken as correct. A damaged file is out of scope for that design.

## Q-111
VERDICT: NOT REAL
FIXED: none
REASON: The manifest is deleted before the two moves, and Reusable requires a matching manifest, so after a half-finished move the next run recombines; the failed run is reported Failed so no stage reads the mixed pair. Moving two files cannot be atomic; Stacker uses the same order.

## Q-128
VERDICT: REAL
FIXED: 48295454
REASON: AGradientImageLeftFromAnEarlierRunIsNotCombinedWhenTheStageIsOff failed: the combine tried to read gradient\gradient.fits with the stage off. Panel image now comes from StageInputs.ForColor, which honors Enabled and a current record.

## Q-129
VERDICT: REAL
FIXED: ed6bee00
REASON: TheStackStageIsReusedWhenTheSavedCombinedImageWasCurrent (Reused case) failed: the outcome was Ran. The new StackOutcome gives Reused for MosaicResult.Reused.

## Q-130
VERDICT: REAL
FIXED: c5d25498
REASON: AStartStageSpelledWithCapitalsIsFoundLikeOneInLowerCase failed: --from Stretch ran the panels (TryRun returned a report, not null). The stage lookup (and StopAfter) is now OrdinalIgnoreCase.

## Q-153
VERDICT: REAL
FIXED: e04207eb
REASON: ARotationGivenAsCrotaTurnsThePixelMatrix and ARotationGivenAsAPcMatrixIsScaledByTheStepsPerPixel failed: Cd11 stayed 0.0032 with CROTA2 = 30 and the PC matrix was ignored. The matrix is now built from CD, else CDELT with PC, else CDELT with CROTA2.

## Q-154
VERDICT: REAL
FIXED: e04207eb
REASON: AHeaderInRadiansIsReadAsDegrees failed: RA read as 1.5708 instead of 90. CUNIT (deg, rad, arcmin, arcsec) is now applied; an unknown unit is refused.

## Q-155
VERDICT: NOT REAL
FIXED: none
REASON: The report's expectation is wrong: the FITS default for a missing CRPIXj is 0, not 1, and a header giving one CRPIX without the other is malformed; the code's fallback (both absent or incomplete, center) is a deliberate heuristic covered by WithNoReferencePixelTheReferencePositionIsTheCenterOfTheImage.
