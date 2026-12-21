## Q-118
VERDICT: REAL
FIXED: 92d1fe02
REASON: The WVSHARP and WVDENOIS cards used "0.##", so 0.125 was recorded as 0.13. They now use the round-trip format. A fast test calls Describe directly.

## Q-119
VERDICT: NOT REAL
FIXED: none
REASON: HasCurrentResult answers whether the saved image was made from these files and settings, and downstream stages use it to read that image. ForceRebuild only affects Plan. Sharpener.HasCurrentResult and Denoiser.HasCurrentResult ignore it the same way.

## Q-135
VERDICT: REAL
FIXED: a0c84198
REASON: Below compared the stored path to a backslash-normalized folder, so a stored "C:/Data/x.fits" never matched. Remove and Restore by folder silently skipped it. Below now normalizes the separator.

## Q-136
VERDICT: REAL
FIXED: aa76f999
REASON: The project reader accepted a hand-edited panels.next at or below a listed panel number, so a new panel got a duplicate number. The reader now raises next above every listed panel.

## Q-137
VERDICT: REAL
FIXED: b80a2562
REASON: ApplyRunPanels stored a NaN or infinite center with Solved=true, and the project file could then not be saved. A non-finite center now leaves the panel unsolved.

## Q-139
VERDICT: NOT REAL
FIXED: none
REASON: Overflow needs sample values near 2e38. Real images are 0 to 1 or camera counts of tens of thousands, so no user can reach it.

## Q-144
VERDICT: REAL
FIXED: 2b37f1c1
REASON: The CPU reference used a luminance floor of 1e-7, but the spec (research R2) and the GPU shader use 1e-6. Dark pixels were scaled up to 17x on the CPU. The floor is now 1e-6.

## Q-146
VERDICT: NOT REAL
FIXED: none
REASON: No input reproduces it. If many B stars map into A, the bounding box of the mapped stars is large and so is inA, so the Min does not shrink the requirement in the claimed way. The corner-overlap case is already covered by an existing test.

## Q-150
VERDICT: NOT REAL
FIXED: none
REASON: The size text only reads "0 KB" below 52 bytes. A real run needs megabytes or gigabytes, and the reported input (50 bytes needed, 10 bytes free) cannot occur.

## Q-156
VERDICT: NOT REAL
FIXED: none
REASON: The Unsharp step receives the already rendered display picture, which has no count plane. ToneService measures it with null counts on purpose, and AutoUnsharpMask follows that.

## Q-157
VERDICT: NOT REAL
FIXED: none
REASON: ToneService builds a new AutoSearchContext for each call, carrying the Measured object of that same picture, and keeps a picture only while its key matches. A context is never reused across pictures. AutoSharpener and AutoWaveletSharpener use the same pattern.
