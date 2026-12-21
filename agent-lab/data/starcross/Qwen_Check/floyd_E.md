## Q-126
VERDICT: REAL
FIXED: f28b30d9
REASON: With both denoise strengths 0 the notice told the user to add --denoise or turn denoise.enabled on, which was already done. The notice now names the zero strengths and says to raise denoise.brightness or denoise.color.

## Q-127
VERDICT: REAL
FIXED: d0c36a7f
REASON: stretch run resolved the settings twice (ResolveStretch, then TryPrepareProjectStage) and each printed the unknown-setting warning; the first resolution no longer prints them (red: the warning appeared twice, green: once).

## Q-131
VERDICT: REAL
FIXED: 43fbe4f2
REASON: GivenSettings took the last option in the array for a key, so the hidden --colour always beat --color. It now takes the option typed last on the command line (red: 0.9 instead of 0.2).

## Q-132
VERDICT: REAL
FIXED: 4e930eb5
REASON: Only the run command has --rebuild-from, but the shared advice named it for every stage command. It is now named only when the caller (run) says it has the option.

## Q-140
VERDICT: REAL
FIXED: 77a16c13
REASON: sharpen run with sharpen.enabled false printed "both 0: nothing to do" although a strength was typed; it now forces the section on like the sibling denoise run (red: that message; green: it goes on to the image check).

## Q-145
VERDICT: REAL
FIXED: 2b8eb0c5
REASON: The parser takes --name=value, but RegisterNames only registered the two-token form, so the name stayed in the support bundle (red: the name was not in the .names file). The --NAME spelling is not an option of the case-sensitive parser, so it needs nothing.

## Q-147
VERDICT: REAL
FIXED: 4ba81351
REASON: NormalizeRun called LocalNormalizer.Run with no token and no Ctrl+C handler; it now goes through RunWithCancellableBackend like the other stage commands. No fast test can press Ctrl+C, so this one has no red test; the shared path is covered by the other commands' tests.

## Q-151
VERDICT: REAL
FIXED: 0c98bf41
REASON: The refusal named Taken[0], the first taken file, not the requested --file (red: it named the dark, not l2.fits). It now picks the entry for the requested file.

## Q-152
VERDICT: NOT REAL
FIXED: none
REASON: Path.GetFullPath on .NET does not reject * or ? in a path, so a directory such as bad*name gets the clean refusal with exit 2; a test of it passed on the unfixed code and was dropped.

## Q-158
VERDICT: NOT REAL
FIXED: none
REASON: string.Create(provider, $"...") with an interpolated literal binds to the DefaultInterpolatedStringHandler overload, so braces in the destination are never parsed as a format; a test with a project named ni{1}ght and --copy-files passed on the unfixed code and was dropped.

## Q-165
VERDICT: REAL
FIXED: c27ce6fa
REASON: gradient run let the later-listed --no-rejection win over --rejection. The pair is now refused with exit 2 like --normalize with --no-normalize.

## Q-166
VERDICT: REAL
FIXED: 43fbe4f2
REASON: Same GivenSettings cause as Q-131 for --denoise-color and the hidden --denoise-colour on run (denoise run is the Q-131 case); one fix covers both.
