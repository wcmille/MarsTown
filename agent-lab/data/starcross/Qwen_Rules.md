# What these files are meant to do

Part of the Qwen Bug Hunt; moved here from Starcross `docs/` on 2026-12-21 (see `../../README.md`, Moved from Starcross).

## src/Starcross.App.Core/Editing/RefineStepViewModel.cs

- Selecting the step starts no preview; moving a control does. Entering, leaving, previewing or comparing never changes zoom or pan.
- "After" applies only switched-on sections, in order: Sharpen, wavelet sharpen, noise reduction. Switching a section off keeps its values.
- Flipping Before/After makes no new picture unless the area, strengths or image changed. One display stretch from the whole linear input is used; the Stretch step's settings are ignored.
- With noise reduction on and no current sharpened image saved, the combined preview is deliberately approximate and says so.
- A slider drag saves and records undo only on release; only the newest preview shows.
- The step reads Off only when every section is off or does nothing. A skipped deconvolution (too few stars, or stars already sharp) with noise reduction off still reads Done, with a warning.
- Changing a control drops an Auto search: that control keeps the user's value, the others keep the best found. Auto moving sliders does not count as a user change.
- Auto has no time or trial limit. Finished trials are saved with the project even when stopped or dropped, but not reused after the input image or relevant settings change.

## src/Starcross.App.Core/Projects/ProjectSessionController.cs

- Opening another project saves the current one first, and is refused while a run is active. Save As deliberately does not save the current one, so the original file stays unchanged.
- Save As is allowed on read-only projects, not during a run. The copy gets a new identity and an empty working folder; interim images are not copied.
- A project cannot be writable in two windows; one claimed by another window is read-only. The window releases its old claim when it switches to a project with a different identity, but may retake its own.
- A project from a newer version is read-only; no question or repair changes it. Files from before version 0.0.0.1 are refused, not converted.
- A project with missing files still opens, with a warning. Folders are not remembered, so new files in them do not appear on reopening.
- Opening a picture with embedded project data asks where to save a new project; canceling opens nothing. The picture is never modified.
- The last ten successfully opened or created projects are kept in user preferences, not in the project. An unwritable preferences file leaves the list working for the session.
- Closing during an Auto search first stops it, keeping trials.

## src/Starcross.Pipeline/Stages/AsteroidPipelineStage.cs

- Detection is off by default; when off the stage is skipped without blocking later steps, and saved results are kept. Playing this step (not others) switches it on.
- It needs at least three frames with timestamps. Frames rejected by quality are excluded unless overruled. It reads aligned (not normalized) frames, with one or three channels.
- Missing sky solution is not a failure: pixel results are reported with the reason. A solution found later is added to existing detections without detecting again. Image files are never changed.
- Minimum SNR only filters what is shown or exported; it is not part of the reuse check. Detection always runs down to SNR 5.
- Results from earlier detection rules or another manifest version are not reused, and their review states are not carried over.
- A run confirms only Uncertain candidates that match a known asteroid; it never changes a status the user set.
- No stored orbit data, a failed download or no sky solution does not fail the run; each candidate says why it was not checked.
- Reused results still get any missing known-asteroid check.

## src/Starcross.Asteroid/Detection/TrackletLinker.cs

- Required matches are max(min(minimum setting, frame count), 40% of the frames where the path is inside the covered image, rounded up, 3). Unseeable frames do not count against it.
- A match's brightness must be within a factor of 2.5 of the track's median. The nearest signal of suitable brightness wins, which may not be the nearest signal.
- Size and elongation must be consistent relative to each frame's stars, within a tolerance that widens for fainter signals.
- A match whose place is still at least half as bright after the object moved away is discarded. If no frame can judge it, it counts as before. A track losing matches is retested; a rejected track frees its signals.
- Multi-night tracks may curve gently and shift slightly between nights; one straight line over all nights is not required.
- Uncovered or NaN pixels are no measurement at all, not evidence against a candidate.
- Speed range and minimum matched frames limit detection; Minimum SNR does not.
- Results must be deterministic, and duplicate seed pairs are deliberately evaluated only once.

## src/Starcross.Calibration/Calibrator.cs

- A dark removes the bias, so bias is subtracted from a light only when no dark is used. Flats are always bias-corrected. A bias master is built even if unused.
- Darks are never scaled. A temperature mismatch warns and the dark is still applied. A dark with different gain or exposure is not assigned automatically, though the user may assign it.
- Missing darks, flats or bias never stop a run. A light with nothing to apply is not copied: its output path is the source path.
- Unreadable, wrong-size or unusable calibration frames are excluded and reported; the rest are used. One frame is used as is; small sets take a plain mean without rejection.
- A flat divisor that is non-finite or below the floor becomes 1 and is counted. Color flats are normalized per Bayer position. Negative values are not clamped.
- Reuse compares input file name, size, modified time and settings, not file contents. Reused masters are not loaded.
- A missing or changed library master stops calibration instead of calibrating without it.
- Low memory means working in bands, never refusing. Cancel or failure keeps outputs already recorded in the manifest.

## src/Starcross.Debayer/Debayerer.cs

- A three-channel input is passed on unchanged with nothing written. A single-plane input with no pattern is refused, since it may be monochrome.
- The pattern comes from the frame, else the project. If they disagree, or neither exists, only that light fails; the others continue. No pattern shift is ever guessed.
- Input is the calibrated file when it exists, otherwise the original light. Lights need not be the same size.
- Each recorded sample is kept exactly; nothing is clamped, scaled or balanced. Non-finite values are counted, not repaired.
- Frames are mirror-padded by 4 pixels without repeating the edge pixel, then cropped. Tile boundaries must be even; frames under 3 x 3 are refused.
- A result is reused only when input name, length, write time, pattern, method and options fingerprint match; reused lights are not decoded. Rebuild ignores the record.
- Output deliberately drops Bayer header keywords, recording the pattern under another key.
- Cancel keeps finished results and their manifest entries; an earlier result is never overwritten by a partial file. Manifest saves are batched.
