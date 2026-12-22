# Qwen findings

Reports from a local model (Qwen Bug Hunt, Starcross tools/qwen-hunt.ps1, now agent-lab qwen-hunt.ps1; moved from Starcross docs/ on 2026-12-21). None is true until reproduced. Each report's status is in Qwen_Triage.md.

## src/Starcross.Cli/Program.Project.cs lines 1-300

Checked: src/Starcross.Cli/Program.Project.cs lines 1-300 @ c009dafced56ac071d4618d81a5b461fbea4c93d
2026-12-20 03:31, qwen3.8:27b, commit e6213dff, 3.7 min, 2 reported

### Q-95

```text
SUMMARY: the command prints "Files added: 3" and then says "Nothing was saved", so the output claims the files were added to a project file that was never written
METHOD: BuildAddCommand
LINE:                 Console.WriteLine($"Files added: {added.Added}");
INPUT: a project file my.starcross whose frames are not yet in it; a folder C:\photos\lights outside the user data directory holding 3 images; the command `starcross project add my.starcross --folders C:\photos\lights` with neither --accept-paths nor --copy-files
CALLER: the action of Program.BuildAddCommand (src/Starcross.Cli/Program.Project.cs, lines 249-274) passes the roots into Program.SaveChange, whose call to Program.StoreProject (src/Starcross.Cli/Program.Paths.cs, lines 83-95) then refuses the save and returns 2
EXPECTED: the "Files added" count should only be reported once the save has succeeded, as `project new` does by printing its totals only after StoreProject returns 0
ACTUAL: the change lambda prints "Files added: 3" before SaveChange calls StoreProject; StoreProject then prints "error: the project would store the full paths of folders outside the user data directory ... Nothing was saved." and returns 2, so the transcript contains a false success line with exit code 2
```

### Q-96

```text
SUMMARY: when the target project file already exists, the command scans every frame folder first and only then reports "already exists", so a large library is fully scanned before the inevitable error appears
METHOD: New
LINE:         if (File.Exists(full) && !force)
INPUT: an existing file C:\pics\my.starcross; a lights folder C:\pics\lights with thousands of images; the command `starcross project new C:\pics\my.starcross --lights C:\pics\lights` without --force
CALLER: the action of Program.BuildNewCommand (src/Starcross.Cli/Program.Project.cs, lines 67-108) passes the target path to New, which calls ProjectFactory.Create (src/Starcross.Core/Inventory/ProjectFactory.cs, line 51) and then AddTo before reaching the existence check
EXPECTED: the "already exists; use --force" error, a cheap string check, should be reported immediately, before any folder is scanned
ACTUAL: ProjectFactory.Create and AddTo first enumerate and recognize every image in the given folders (minutes for a large library), and only after that does the check at line 134 print the "already exists" error and return 1

I considered further candidates (`ParseType`'s numeric guard, `--as` requiring a skipped folder to exist, the un-trimmed paths in the `new` output listing, `SaveChange`'s `ArgumentException` message split) and could not show any of them wrong for a concrete input, so I report the two above.
```

## src/Starcross.Cli/Program.Project.cs lines 301-600

Checked: src/Starcross.Cli/Program.Project.cs lines 301-600 @ c009dafced56ac071d4618d81a5b461fbea4c93d
2026-12-20 03:36, qwen3.8:27b, commit e6213dff, 5.4 min, 1 reported

### Q-97

```text
SUMMARY: asking to rename two panels in one command renames only the first pair, and the command still exits 0 and prints "Saved".
METHOD: BuildPanelCommand
LINE: `                return ProjectEdits.RenamePanel(snapshot.Project, Existing(renamed[0]), renamed[1]);`
INPUT: a project with panels 1 and 2, then `starcross panel project.starcross --rename 1 Alpha --rename 2 Beta`. `--rename` is declared as `Option<string[]>` with `AllowMultipleArgumentsPerToken = true` (line 559-563), so System.CommandLine concatenates the two occurrences into `renamed = ["1", "Alpha", "2", "Beta"]`, which passes the validation at line 573 (`moves` is false, `renamed.Length > 0` is true, so neither clause fires) and reaches the `!moves` branch.
CALLER: the user's command line, parsed in `ExecuteInvariant` in `src/Starcross.Cli/Program.cs` and dispatched to the `panel` command's action.
EXPECTED: either both renames are applied, or the command is refused with an error, as it is for the other over-specified combinations (e.g. `--files` + `--rename`).
ACTUAL: only `RenamePanel(project, 1, "Alpha")` runs — `renamed[2]` and `renamed[3]` are never read — the project is saved, the exit code is 0 and "Saved project.starcross" is printed, while panel 2 keeps its old name and no message mentions the dropped pair.
```

## src/Starcross.Cli/Program.Project.cs lines 601-900

Checked: src/Starcross.Cli/Program.Project.cs lines 601-900 @ c009dafced56ac071d4618d81a5b461fbea4c93d
2026-12-20 03:48, qwen3.8:27b, commit a96f707e, 8.4 min, 3 reported

### Q-98

```text
SUMMARY: removing a calibration file from a group that does not use it reports success and records the file as removed from that group, though it was removed from nothing
METHOD: BuildRemoveCommand
LINE: `return ProjectEdits.RemoveFromGroup(snapshot.Project, LightsOf(GroupOf(snapshot, light)), chosen);`
INPUT: a project whose lights form two groups — group A is {L001} with dark D001, group B is {L002} with dark D002 — then the command `starcross project remove my.starcross --files D002 --group L001`
CALLER: the user's command line, whose values are read at src/Starcross.Cli/Program.Project.cs:746-748 in the action built by BuildRemoveCommand
EXPECTED: an error that D002 is not a calibration of the group holding L001, as the same command already answers "Only calibration files are removed from a group." when a light is named
ACTUAL: the guard at line 768 only checks that the named file is not a light, so the check passes; ProjectEdits.RemoveFromGroup (src/Starcross.Core/Projects/ProjectEdits.cs:61-67) appends a GroupRemoval naming D002 against group A's lights although D002 is not in group A's calibration, so nothing is taken out of the group, yet the command exits 0 with "Saved my.starcross" and the project now holds a bogus "removed from this group" record for D002 that the group-wide `restore --files D002` (ProjectEdits.cs:70-84 undoes it for every group) later touches
```

### Q-99

```text
SUMMARY: the "only calibration files are removed from a group" check misses a light that has already been removed from the project, so a light gets written into a group's calibration removals
METHOD: BuildRemoveCommand
LINE: `if (snapshot.PathsOf(FrameType.Light).Intersect(chosen, StringComparer.OrdinalIgnoreCase).Any())`
INPUT: a project with a light group {L001, L005} and dark D001; first `starcross project remove my.starcross --files L005` (L005 leaves the project but stays saved), then `starcross project remove my.starcross --files L005 --group L001`
CALLER: the user's command line, whose values are read at src/Starcross.Cli/Program.Project.cs:746-748 in the action built by BuildRemoveCommand
EXPECTED: "error: Only calibration files are removed from a group." because L005 is a light
ACTUAL: Resolve still finds L005 (Program.Project.cs:703-708, through the project's retained file lists and frame IDs), but snapshot.PathsOf(FrameType.Light) (src/Starcross.Calibration/ProjectSnapshot.cs:84) holds only the project's current frames, so the intersection is empty, the check passes, and a GroupRemoval naming light L005 as a removed calibration is saved into the project
```

### Q-100

```text
SUMMARY: naming a project's folder through a junction or symbolic link is rejected with "is not a folder of the project" even though the folder physically contains the project's files
METHOD: FolderOfProject
LINE: `return project.Files.Any(f => FolderPaths.IsInside(full, f.Path))`
INPUT: a project holding D:\astro\lights\l1.fits; a junction C:\astro pointing at D:\astro; then `starcross project remove my.starcross --folder C:\astro\lights`
CALLER: BuildRemoveCommand and BuildRestoreCommand in src/Starcross.Cli/Program.Project.cs (lines 759 and 797), which pass the user's --folder value
EXPECTED: the folder is recognized as containing the project's file (link resolved, as the codebase's folder-comparison facility FolderPaths.Canonical does in src/Starcross.Core/FolderPaths.cs:10-31) and the file under it is removed
ACTUAL: FolderPaths.IsInside (src/Starcross.Core/FolderPaths.cs:33-37) is a plain case-insensitive prefix test with no link resolution, so C:\astro\lights\l1.fits does not match D:\astro\lights\l1.fits and the command answers "error: C:\astro\lights is not a folder of the project."
```

## src/Starcross.Cli/Program.Project.cs lines 901-991

Checked: src/Starcross.Cli/Program.Project.cs lines 901-991 @ c009dafced56ac071d4618d81a5b461fbea4c93d
2026-12-20 03:52, qwen3.8:27b, commit a96f707e, 3.6 min, 1 reported

### Q-101

```text
SUMMARY: ignoring a temperature or offset warning for a group that has no such warning shown is accepted, and the saved ignore then silently swallows the warning whenever that group later develops a temperature or offset problem.
METHOD: BuildIgnoreCommand
LINE:                     _ => [.. lights],
INPUT: a project whose light group (lights L001, L002) shows no temperature warning because the lights record the same temperature; run `starcross project ignore myproject.starcross temperature --group L001`; afterwards the group's lights come to record temperatures differing beyond the tolerance (e.g. one light's recorded temperature is corrected or re-read differently) and the project is inspected again.
CALLER: src/Starcross.Cli/Program.Project.cs, BuildProjectCommand (line 29) registers the `ignore` subcommand; the `kind` argument and `--group` value are passed in by the user from the command line.
EXPECTED: the command should behave like it does for `filters` and `old-flats`: since no temperature warning is currently shown for that group, it should refuse with `error: There is no temperature warning to ignore.` (exit 2) and leave the project file unchanged.
ACTUAL: `files` is the group's full light list, which is non-empty, so the guard on lines 971-973 never fires and `ProjectEdits.Ignore` (src/Starcross.Core/Projects/ProjectEdits.cs:208) saves an `Ignored` entry for `Temperature` covering every light of the group (exit 0, "Saved ..."). Later, when the analyzer raises the temperature mark for the group (src/Starcross.Calibration/Analysis/ProjectAnalyzer.cs:188), `ProjectAnalyzer.Ignoring` (ProjectAnalyzer.cs:72-75) removes it because every light of the group is in the ignore set, so the warning is never shown to the user and nothing in the status output reveals it was suppressed.
```

## src/Starcross.Cli/Program.Run.cs lines 1-300

Checked: src/Starcross.Cli/Program.Run.cs lines 1-300 @ 458cf83f7eebf9d09d22805fc3c2d2802f8d6877
2026-12-20 03:57, qwen3.8:27b, commit 57cf862e, 5.1 min, 1 reported

### Q-102

```text
SUMMARY: Giving both the documented `--denoise-color` option and the hidden legacy `--denoise-colour` alias silently discards the value you typed for `--denoise-color`, and the run denoises with the alias's value instead.
METHOD: BuildRunCommand
LINE: (legacyDenoiseColor, "denoise.color", () => Invariant(result.GetValue(legacyDenoiseColor))),
INPUT: `starcross run project.starcross --denoise-color 0.8 --denoise-colour 0.2` (both options are supplied on the command line)
CALLER: the `run` command's action in `BuildRunCommand`, src/Starcross.Cli/Program.Run.cs (SetAction at line 148), passing both options to `GivenSettings` in src/Starcross.Cli/Program.SettingsSupport.cs, which builds the settings dictionary fed to `RunPipeline`
EXPECTED: The explicitly typed `--denoise-color` value (0.8) is used, or the pair is refused with a clear "cannot be used together" error, as the sibling pair `--normalize`/`--no-normalize` is handled at line 150
ACTUAL: Both options map to the same `denoise.color` key, and `GivenSettings` keeps `g.Last()` per key, so the hidden `--denoise-colour` entry (line 188, listed last) wins; the run proceeds with 0.2 and the user's 0.8 is dropped with no warning, because there is no conflict check for this pair
```

## src/Starcross.Cli/Program.Run.cs lines 301-581

Checked: src/Starcross.Cli/Program.Run.cs lines 301-581 @ 458cf83f7eebf9d09d22805fc3c2d2802f8d6877
2026-12-20 04:04, qwen3.8:27b, commit e12dee53, 6.6 min, 1 reported

### Q-103

```text
SUMMARY: The command prints an estimated CPU time and then refuses to run anything at all, so the user is told how long a run would take that is never going to happen
METHOD: ExecuteConfiguredPipeline
LINE: `                    Console.Error.WriteLine(CpuEstimator.Estimate(openedProject, options, HostMemory.Default, cancel.Token).Describe());`
INPUT: a project whose lights folder holds images but which has no saved stage results yet (a fresh project), run as `starcross run project.starcross --cpu --from align` (any `--from` past a stage whose result is missing)
CALLER: `src/Starcross.Cli/Program.Run.cs`, `RunPipeline` (line 373), which builds `options.StartFrom = args.From` from the `run` command's `--from` argument and calls `ExecuteConfiguredPipeline`
EXPECTED: the refusal should be the only thing printed, the way `--plan` behaves (the refusal check in `PipelineRunner.Run` happens before the plan-only return, so no estimate is printed there); a time estimate should only be printed for a run that will actually start
ACTUAL: `CpuEstimator.Estimate` counts only stages whose action is `Run` (`src/Starcross.Pipeline/CpuEstimator.cs:103-108`), and the missing earlier stages are merely marked `Skipped` with `ResultState.Missing` (`src/Starcross.Pipeline/RunPlanner.cs:206-214`), so it prints "Estimated CPU time: about N to M (a rough figure)." on the error stream; then `PipelineRunner.Run` hits the missing-prerequisite check (`src/Starcross.Pipeline/PipelineRunner.cs:109-113`) and returns `RunState.Refused`, and line 532 prints `error: The calibrate stage has no saved result, so the run cannot start from align. Run calibrate first.` — the run exits without doing the work the estimate just timed
```

## src/Starcross.Cli/Program.cs lines 1-300

Checked: src/Starcross.Cli/Program.cs lines 1-300 @ 6f990c5c0e14ec16afc34ea59cd34dda3bebca40
2026-12-20 04:10, qwen3.8:27b, commit e12dee53, 6.3 min, 2 reported

### Q-104

```text
SUMMARY: giving an output (or input) path with a character Windows forbids makes the command die with "Starcross stopped because of an unexpected problem" and a crash report, instead of a clean error with the exit code the command's contract promises for invalid arguments
METHOD: Convert
LINE: `var full = Path.GetFullPath(output);`
INPUT: a valid input image `in.fits`, then the command `starcross image convert in.fits "out|name.fits"` (a pipe, or any of `< > " ? *`, in the path)
CALLER: the action of `BuildConvertCommand` in src/Starcross.Cli/Program.cs (lines 224–225) passes the user's arguments straight into `Convert`
EXPECTED: an "error:" line on stderr and exit code 2, as the contract for this command says ("Exit code 0 on success, 1 for load or save failures, 2 for invalid arguments") and as the same method does for the other invalid inputs (unknown `--format`, missing file)
ACTUAL: `Path.GetFullPath` throws `ArgumentException` ("Illegal characters in path.") at line 257, which is outside `Convert`'s try block (line 269); `RunSession`'s general handler (src/Starcross.Cli/Program.Diagnostics.cs:151–160) then prints "error: Starcross stopped because of an unexpected problem" and "A crash report was written to …" and exits 1. The same happens for the input, where `ImageFileReader.ReadAll` (src/Starcross.Imaging/ImageFileReader.cs:109) opens the raw path and the `ArgumentException` is not in its `IOException or UnauthorizedAccessException` filter, unlike `FileIdentity.IsSameFile`, which deliberately catches it ("Not a usable path at all; whoever writes to it says why").
```

### Q-105

```text
SUMMARY: when the saved interim-image folder is an empty or blank string, every `starcross` command — even ones that never touch interim images — ends in a crash report and exit code 1 instead of refusing the setting
METHOD: ExecuteInvariant
LINE: `using var interim = preferences.Storage.InterimFolder is { } folder ? WorkingFolder.UseRoot(folder) : null;`
INPUT: hand-edit the preferences file to hold `{ "storage": { "interim_folder": "" } }` (the `settings set` command itself rejects a blank value, so this is reached by editing the file, as the contract's "missing or read-only interim folder" case assumes is possible), then run any command, e.g. `starcross working-folder`
CALLER: `Main` → `Execute` → `ExecuteInvariant` (src/Starcross.Cli/Program.cs:18, 28); the statement runs inside the lambda passed to `RunSession` at line 82, before the chosen command's action
EXPECTED: a refusal about the setting with exit code 2, per specs/015-settings-preferences/contracts/cli.md ("A saved or given device that is missing or unsuitable exits 2; so does a missing or read-only interim folder") and as the pipeline commands get from `WorkingFolder.CheckRoot`, which treats the blank path as a missing folder
ACTUAL: `"" is { } folder` is true, so `WorkingFolder.UseRoot("")` is called and its `ArgumentException.ThrowIfNullOrWhiteSpace` (src/Starcross.Core/WorkingFolder.cs:42) throws; nothing catches an `ArgumentException`, so `RunSession`'s general handler (src/Starcross.Cli/Program.Diagnostics.cs:151–160) reports "error: Starcross stopped because of an unexpected problem", writes a crash report, and exits 1 — and the clean exit-2 path in `InterimFolderUsable` is never reached for any command.
```

## src/Starcross.Cli/Program.cs lines 301-345

Checked: src/Starcross.Cli/Program.cs lines 301-345 @ 6f990c5c0e14ec16afc34ea59cd34dda3bebca40
2026-12-20 04:11, qwen3.8:27b, commit e12dee53, 1 min, 1 reported

### Q-106

```text
SUMMARY: The observation date is printed with a literal "Z" even when the stored value carries a non-UTC offset, so the reported time is the local wall-clock time mislabeled as UTC
METHOD: Info
LINE: Console.WriteLine($"  Observation date: {meta.ObservationDate?.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture) ?? "unknown"}");
INPUT: An XISF file whose observation start is written with an explicit zone, e.g. <Property id="Observation:Time:Start" value="2026-01-01T18:30:00+01:00"/>, run as starcross info shot.xisf
CALLER: BuildInfoCommand in src/Starcross.Cli/Program.cs (line 298, command.SetAction(result => Info(result.GetValue(files) ?? [])))
EXPECTED: The program prints the instant in UTC — 2026-01-01T17:30:00Z — or the offset honestly (as the export path does with the "K" format in src/Starcross.Export/ExportMetadata.cs:55)
ACTUAL: MetadataMapper.Date (src/Starcross.Imaging/MetadataMapper.cs:183-191) parses the value into a DateTimeOffset that keeps the +01:00 offset, and line 326's format string appends a literal Z to the unconverted local fields, printing "Observation date: 2026-01-01T18:30:00Z" — a UTC time one hour wrong
```

## src/Starcross.Cli/Program.Stack.cs

Checked: src/Starcross.Cli/Program.Stack.cs @ c15300fc92c15f0f90e7c132b9db6a387cd16e8e
2026-12-20 04:17, qwen3.8:27b, commit e12dee53, 6 min, 0 reported

## src/Starcross.Cli/Program.Export.cs lines 1-300

Checked: src/Starcross.Cli/Program.Export.cs lines 1-300 @ ce287ae5fa5713237160d9fb1c60739290683db9
2026-12-20 04:22, qwen3.8:27b, commit e12dee53, 5.1 min, 2 reported

### Q-107

```text
SUMMARY: A `--compression` value with a leading or trailing space is rejected, even though the same padded values are accepted for `--format` and `--crop`.
METHOD: TryParseCompression
LINE: `if (packing.ToUpperInvariant() is not ("NONE" or "DEFLATE"))`
INPUT: `starcross export in.fits out.tif --compression " deflate"` (a space before "deflate", as happens when pasting a command)
CALLER: Program.Export.cs `BuildExportCommand` wires the `--compression` option into `RunExport` (lines 55–79), which calls `TryParseCompression` via `TryParseExportCommand` (line 167)
EXPECTED: " deflate" is treated as `deflate` and the TIFF is written, the way `--format " png"` is accepted by `ParseFormat` (line 83) and `--crop "1, 2, 3, 4"` is accepted by `ParseCrop` (line 104), both of which Trim
ACTUAL: exit 2 with `error: " deflate" is not a TIFF compression; use none or deflate.` and no file written
```

### Q-108

```text
SUMMARY: Exporting a picture whose path is longer than 260 characters dies with an unhandled exception and a crash report instead of the clean `error:` message every other bad path gets.
METHOD: RunExport
LINE: `var input = Path.GetFullPath(line.Input);`
INPUT: an existing input file at a path over 260 characters, e.g. `starcross export C:\a\<very long nested folder chain>\in.fits out.png`
CALLER: Program.cs `ExecuteInvariant` (line 93) invokes the action built by `BuildExportCommand`, which calls `RunExport`
EXPECTED: a clean refusal (or a successful export), matching the codebase's own handling of this exact exception at the other two `Path.GetFullPath` sites — `FileIdentity.IsSameFile` (FileIdentity.cs line 27) and `ProjectFile.FullPath` (ProjectFile.cs line 139), both of which catch `PathTooLongException` and turn it into a normal error
ACTUAL: `Path.GetFullPath` throws `PathTooLongException`, nothing in `RunExport` catches it (line 125's `File.Exists` returned true for the existing file, so the check there passed), and the failure falls through to the session's unexpected-failure path — per the comment at Program.cs line 92, "the session, which writes the crash report"
```

## src/Starcross.Cli/Program.Export.cs lines 301-545

Checked: src/Starcross.Cli/Program.Export.cs lines 301-545 @ ce287ae5fa5713237160d9fb1c60739290683db9
2026-12-20 04:29, qwen3.8:27b, commit cef9b7df, 7.1 min, 1 reported

### Q-109

```text
SUMMARY: exporting with a `--quality` value outside 1-100 to a non-JPEG file succeeds and silently drops the bad value instead of refusing the command
METHOD: ExecuteExportSource
LINE: `            JpegQuality = line.Quality ?? 92,`
INPUT: `starcross export picture.fits --quality 0 picture.tiff` (quality outside the documented 1-100 range; the target format resolves to TIFF, not JPEG)
CALLER: `RunExport` in src/Starcross.Cli/Program.Export.cs, which passes the parsed `--quality` value into `ExecuteExportSource` (line 150)
EXPECTED: the value is refused before anything is written, naming the option and its allowed range with exit 2, as the contract requires ("Every setting is checked before any file is written ... a bad value names the option and its allowed values or range (exit 2)", specs/013-image-export/contracts/cli.md; the quickstart lists "bad quality refused"), and as this same command already does for `--compression` given to a non-TIFF target
ACTUAL: the range check only runs when the resolved format is JPEG (ImageExporter.Problems), so the TIFF is written and the command exits 0 with the invalid quality silently ignored; the identical `--quality 0` is refused with exit 2 when the target is JPEG or the `--formats` batch contains JPEG
```

## src/Starcross.Mosaic/MosaicBuilder.cs lines 1-300

Checked: src/Starcross.Mosaic/MosaicBuilder.cs lines 1-300 @ ca418b2bd78e88ce02e5df1ec2770b4a0335a020
2026-12-20 04:34, qwen3.8:27b, commit cef9b7df, 4.8 min, 1 reported

### Q-110

```text
SUMMARY: If the saved combined image is emptied or damaged (but not deleted), the next run still reports it reused the previous mosaic, so the user ends up with an empty image or a later stage that fails on the zero-byte file
METHOD: Reusable
LINE: && File.Exists(paths.ImageFile)
INPUT: a successful run of two overlapping panels (result Combined, mosaic.json saved); then the combined image stacked/stack.fits is truncated to 0 bytes (a failed copy, disk corruption, or hand-editing leaves it in place rather than deleted); then the same panels are run again
CALLER: src/Starcross.Pipeline/MosaicPanelRunner.cs, method TryRun (line 77) calls MosaicBuilder.Run with the panel inputs and the project's StackPaths
EXPECTED: the saved image is just as unusable as a deleted one — the test ARebuildOrADamagedOrMissingRecordCombinesAgain shows deleting the image forces a re-combine (Combined) — so a zero-byte image should be detected and the mosaic combined again
ACTUAL: Reusable only checks File.Exists (line 90) and MosaicManifest.Matches, which fingerprints only the input panels (name, paths, length, write time) and the settings — the output image's size or readability is never recorded or checked — so Run (line 56) returns MosaicResult.Reused with the empty file as ImagePath; the pipeline reports the stack stage as reused and the next stage (color) fails reading the zero-byte file as "not a FITS or XISF image", or a run stopped after stack "succeeds" with an empty mosaic
```

## src/Starcross.Mosaic/MosaicBuilder.cs lines 301-563

Checked: src/Starcross.Mosaic/MosaicBuilder.cs lines 301-563 @ ca418b2bd78e88ce02e5df1ec2770b4a0335a020
2026-12-20 04:42, qwen3.8:27b, commit cef9b7df, 7.6 min, 1 reported

### Q-111

```text
SUMMARY: If the final rename of the count map fails, the run reports failure but the combined image on disk is the new one while the count map is still the old run's, so the two output files no longer describe the same data.
METHOD: Write
LINE: File.Delete(ManifestFile(paths));
INPUT: A project that already holds a combined image and count map from an earlier run with different panels; a new run starts (so the new count map will differ), and at the moment of the final rename the existing count file `stacked\stack.count.fits` is held open by another program with exclusive sharing denied, so its `File.Move` throws an IOException while the image rename had already succeeded.
CALLER: src/Starcross.Mosaic/MosaicBuilder.cs, `MosaicRun.Execute` (line 223), invoked through `MosaicBuilder.Run` with the `StackPaths` for the project.
EXPECTED: Per the method's contract ("a failure leaves the earlier pair as it was"), the failure should leave the earlier image/count pair untouched and the run should simply report that the mosaic could not be made.
ACTUAL: `File.Delete(ManifestFile(paths))` and `File.Move(imagePartial, paths.ImageFile, ...)` have already completed, so the disk ends up with the new run's combined image next to the previous run's count map (a mismatched pair that the later stack stage would read as if they came together), the manifest is gone, and the `finally` block only removes the `.partial` files — it cannot restore the image that was already moved.
```

## src/Starcross.Cli/Program.Align.cs

Checked: src/Starcross.Cli/Program.Align.cs @ 9e5c7fcd187d893ed744bc1962f4377e3a02bf7c
2026-12-20 04:45, qwen3.8:27b, commit cef9b7df, 3.4 min, 3 reported

### Q-112

```text
SUMMARY: On a machine with about a terabyte of memory, the Memory line reports it in gigabytes that round to "1000.0 GB" or "2048.0 GB" instead of carrying into terabytes.
METHOD: DescribeAlignMemory
LINE: static string Gb(long? bytes) => bytes is { } b ? (b / (1024.0 * 1024 * 1024)).ToString("0.0", CultureInfo.InvariantCulture) + " GB" : "unknown";
INPUT: a project with one light that needs processing, run on a machine whose available RAM is 2199023255552 bytes (2 TiB), so AlignMemoryReport.SystemRamAvailableBytes is that value
CALLER: Aligner.Run in src/Starcross.Align/Aligner.cs, which builds the AlignMemoryReport that PrintAlign (same file) passes into DescribeAlignMemory
EXPECTED: "Memory: system RAM available 2.0 TB (budget ...)"
ACTUAL: "Memory: system RAM available 2048.0 GB (budget ...)"; any value from 999.95 GiB up is printed as "1000.0 GB" because the "0.0" format rounds it over the unit boundary that is never used
```

### Q-113

```text
SUMMARY: When the corrected lights are made again, a reference the user named can drop out of the re-chosen input list while the old reference object is kept, and the run then dies telling the user their reference is not one of the lights it is aligning.
METHOD: AlignRun
LINE: referenceInput = StageInputs.ChooseReference(stage.Project, chosen, effective) ?? referenceInput;
INPUT: a project with cosmetic correction whose last run did not save the corrected lights; the user runs `starcross align run p.starcross --reference shot1.fit`; the restore makes shot1.fit's corrected file, the re-selection on the previous line now lists that light under the corrected file's name, the lookup by "shot1.fit" finds no match and returns null, so the fallback keeps the old reference object whose path is no longer in the new chosen list
CALLER: RestoreCorrected in src/Starcross.Cli/Program.Backend.cs, which returns true and forces the re-selection, and Aligner.Run in src/Starcross.Align/Aligner.cs, which receives the out-of-step reference (Aligner.cs lines 57-60)
EXPECTED: the reference re-resolved against the new inputs, or the same clean "is not one of the project's lights" error with exit code 2 that the code already gives on line 90
ACTUAL: Aligner.Run throws "The reference light shot1.fit is not one of the lights to align.", caught generically by RunWithCancellableBackend and reported as a run failure, even though that light is in the list under its corrected file name
```

### Q-114

```text
SUMMARY: The method name is matched with letter case, so `--method Lanczos3` or `--method BILINEAR` is rejected as an unknown method.
METHOD: AlignRun
LINE: if (!IsOneOf(methodText, "bilinear", "lanczos3"))
INPUT: the user runs `starcross align run p.starcross --method Lanczos3`, which differs from the valid value only in capitalization
CALLER: the command action in BuildAlignRunCommand in src/Starcross.Cli/Program.Align.cs, which passes `result.GetValue(method)` into AlignRun
EXPECTED: the value accepted, since the method names are a fixed small set and the option description itself spells them lowercase while a user or the shell's casing may not
ACTUAL: `error: "Lanczos3" is not an alignment method; use bilinear or lanczos3.` and exit code 2
```

## src/Starcross.Cli/Program.Color.cs lines 1-300

Checked: src/Starcross.Cli/Program.Color.cs lines 1-300 @ b680639e25ca7f66354cd2710698c31a82a30b34
2026-12-20 04:56, qwen3.8:27b, commit cef9b7df, 10.8 min, 1 reported

### Q-115

```text
SUMMARY: When the stack is monochrome so color calibration is skipped, the report's Memory line says the saved result was reused even though no saved result exists and nothing was reused.
METHOD: DescribeColorMemory
LINE:             return "not measured (the saved result was reused)";
INPUT: A project whose stacked image has one channel (no color record can exist for one, since records are only saved on the calibrated path), run as `starcross color run <project> --cpu` — the exact fixture of `ColorCliTests.AMonochromeStackIsSkippedWithAMessageAndExitZero` (`StackedProject(channels: 1)`).
CALLER: PrintColor in src/Starcross.Cli/Program.Color.cs (line 213), which passes the report Memory from ColorCalibrator.Run's one-channel early return (src/Starcross.Color/ColorCalibrator.cs:62 → ColorOutcomes.Ended → MemoryMeterReports.Report), where nothing has been measured yet because the only `meter.MeasureHostBudget()` call (ColorCalibrator.cs:67) comes after that return, so the report is (null, 0, null, null).
EXPECTED: The Memory line should not claim a saved result was reused when the run was skipped because there is nothing to calibrate; a neutral "not measured" reason, as the sibling commands print "not measured (no light needed processing)" for their skip cases.
ACTUAL: The condition `SystemRamAvailableBytes is null && HostBudgetBytes == 0 && DeviceTileBudgetBytes is null` is true for both "reused" and "skipped (monochrome)", so the mono run prints "Memory: not measured (the saved result was reused)".
```

## src/Starcross.Cli/Program.Color.cs lines 301-301

Checked: src/Starcross.Cli/Program.Color.cs lines 301-301 @ b680639e25ca7f66354cd2710698c31a82a30b34
2026-12-20 04:56, qwen3.8:27b, commit cef9b7df, 0.1 min, 0 reported

## src/Starcross.Cli/Program.Quality.cs

Checked: src/Starcross.Cli/Program.Quality.cs @ de5293a982b4d477b738993fa168db1ad4bed30b
2026-12-20 05:00, qwen3.8:27b, commit cef9b7df, 3.3 min, 1 reported

### Q-116

```text
SUMMARY: Marking one of two lights that share a file name but sit in different folders silently applies the mark to both, so a light you did not keep is kept anyway.
METHOD: MarkLight
LINE: var name = LightNames.ShortestUnique(matches[0], lights);
INPUT: A project whose lights include `setA\IMG_001.jpg` and `setB\IMG_001.jpg` (identical file name, different folders), where setB is a poor light that would score below the minimum. Type `starcross quality mark <proj> "setA\IMG_001" keep`, then `starcross quality run <proj> --cpu`.
CALLER: src/Starcross.Cli/Program.Quality.cs, BuildQualityMarkCommand (the `quality mark` command action) passing the typed light name "setA\IMG_001" into MarkLight.
EXPECTED: Only setA\IMG_001.jpg is kept ("decided by you"); setB\IMG_001.jpg is left out because its score is below the minimum.
ACTUAL: `ShortestUnique` disambiguates to "setA\IMG_001.jpg", but `QualityMarks.Set` stores `Path.GetFileName(...)` = "IMG_001.jpg", and at run time `IsKept`/`IsRejected` → `NameMatches` → `LightNames.Matches` also reduce the stored name to `Path.GetFileName`, so "IMG_001.jpg" matches both lights — setB is kept and printed as "decided by you" too. The confirmation line even reads "setA\IMG_001.jpg: marked keep", reinforcing that only setA was affected.
```

## src/Starcross.Cli/Program.Folders.cs

Checked: src/Starcross.Cli/Program.Folders.cs @ 7b37f32ad0f0507357b46b7599606e8a19535175
2026-12-20 05:05, qwen3.8:27b, commit cef9b7df, 5.5 min, 1 reported

### Q-117

```text
SUMMARY: If the frame catalog database is damaged or cannot be opened, every gated stage command dies with "Starcross stopped because of an unexpected problem" and a crash report instead of a normal error, even though all of the project's files are present
METHOD: FilesReady
LINE:         project = ReadFromCopies(ProjectFile.Open(file).Project);
INPUT: A project file that opens fine and whose files all exist, with the frame catalog at the default data root path (`catalog.db`) containing something SQLite cannot read — for example a text file saved over it by a bad backup restore — then `starcross calibrate run myproject.starcross --cpu`
CALLER: src/Starcross.Cli/Program.Calibrate.cs, BuildCalibrateRunCommand (line 87, `GateOnMissingFiles(command, file)`)
EXPECTED: A normal one-line `error:` message naming the problem with the catalog and exit code 1, like the command's other failures (for example "the lights cannot be read")
ACTUAL: `ReadFromCopies` → `SourceCopyLoader.Load` → `SqliteFrameCatalog.OpenAsync` (opened in `ReadWriteCreate` mode against the existing corrupt file) throws a `SqliteException`/`IOException`, none of which is a `ProjectFileException`, so the catch at line 31 does not take it; the exception escapes `FilesReady` and the wrapped action into the session handler at Program.Diagnostics.cs:151, which writes a crash report and prints "error: Starcross stopped because of an unexpected problem." The same happens for align, cosmetic, debayer, normalize, quality and stack, since they all use this gate
```

## src/Starcross.Sharpen/WaveletSharpener.Run.cs

Checked: src/Starcross.Sharpen/WaveletSharpener.Run.cs @ e688536106af83ba96ac75f667c6513226225c14
2026-12-20 05:09, qwen3.8:27b, commit cef9b7df, 3.9 min, 2 reported

### Q-118

```text
SUMMARY: the sharpen strengths written into the sharpened image's header are rounded to two decimal places, so the recorded setting does not match what was applied
METHOD: Describe
LINE: string.Join(' ', values.Select(v => v.ToString("0.##", CultureInfo.InvariantCulture)));
INPUT: a successful wavelet sharpening run with a sharpen strength of 0.125 (WaveletSharpenOptions(sharpen: [0.125, 0, 0, 0, 0])) on a valid linear image
CALLER: WaveletStage.Run (src/Starcross.Pipeline/Stages/WaveletStage.cs) calls WaveletSharpener.Run with those options, which calls Describe (line 118)
EXPECTED: the WVSHARP card shows the applied strengths, i.e. "0.125 0 0 0 0" (the same values are kept round-trip in the options fingerprint)
ACTUAL: 0.125 is formatted with "0.##" as "0.12" (round-to-even), so the card reads "0.12 0 0 0 0" — a different, lower strength than was applied; a strength of 0.996 would read as "1"
```

### Q-119

```text
SUMMARY: with ForceRebuild set, HasCurrentResult still reports the saved wavelet image as current while Plan for the same files and options says to recompute
METHOD: HasCurrentResult
LINE: && (options is null || record.OptionsFingerprint == options.Fingerprint);
INPUT: a valid saved result (manifest plus image from an earlier run), then a call with the same strengths but forceRebuild: true (e.g. WaveletSharpenOptions(sharpen: [0.5, 0, 0, 0, 0], forceRebuild: true))
CALLER: StageInputs (src/Starcross.Pipeline/StageInputs.cs, line 889) passes options.Wavelet to HasCurrentResult
EXPECTED: per WaveletSharpenOptions.ForceRebuild ("Whether to ignore any current saved result and recompute") the saved result should not be reported as current; Plan does exactly this by returning LightAction.Run when ForceRebuild is set
ACTUAL: returns true, because ForceRebuild is neither checked in HasCurrentResult nor part of OptionsFingerprint, so the two public methods disagree on whether the same saved result is usable
```

## src/Starcross.Cli/Program.Debayer.cs

Checked: src/Starcross.Cli/Program.Debayer.cs @ ec312f6adf34d5fb3db8f1c3cedcd009be77d8d1
2026-12-20 05:16, qwen3.8:27b, commit cef9b7df, 6.8 min, 2 reported

### Q-120

```text
SUMMARY: With cosmetic correction on, `starcross debayer run` can silently debayer the uncorrected calibrated lights — hot/cold pixels unrepaired — report each as a normal "processed" with no warning, and the wrong result then stays "current" for later runs even with --rebuild.
METHOD: DebayerRun
LINE:                 var report = Debayerer.Run(
INPUT: A mosaic project with lights whose cosmetic correction is on: run `starcross run` (a run computes the corrected lights in memory and saves no corrected file; the debayered records are "made from the calibrated file + the correction settings"). Then change the correction (for example `starcross settings set cosmetic.hot 9`), then run `starcross debayer run proj.starcross`.
CALLER: src/Starcross.Cli/Program.Debayer.cs, BuildDebayerRunCommand (the command action at lines 45–47 invokes DebayerRun with these arguments).
EXPECTED: Per specs/045 ("it must never debayer uncorrected calibrated files while correction is on") and the restore path this command itself installs (UnsavedCorrectionRestore), the correction should be rebuilt from the calibrated lights first and the debayered images made from the corrected lights.
ACTUAL: Because the saved debayer records no longer match the current correction settings, `AlreadyDebayered` refuses to link each input to the missing corrected file, so every selected input is the bare calibrated light with `Correction == null`; `UnsavedCorrectionRestore.IsNeeded` then sees no input referencing a missing corrected file and restores nothing (Program.Debayer.cs:90), and `Debayerer.Run` debayers the uncorrected lights, prints "A: processed / B: processed" and exits 0 with no warning. The new records are stored with no correction, so a later `debayer run` reuses (or, with --rebuild, recomputes) the uncorrected image as the current one.
```

### Q-121

```text
SUMMARY: The same light is reported as "non-finite input values: N" on the run that processes it and "non-finite input values: 0" on the next run that reuses its saved result, so the report states a false fact about the input.
METHOD: PrintDebayer
LINE:                 Console.WriteLine($"  pattern {pattern.ToText()} (from {from}), non-finite input values: {light.NonFiniteCount.ToString(CultureInfo.InvariantCulture)}");
INPUT: A mosaic light containing 3 NaN pixels: `starcross debayer run proj.starcross` prints "non-finite input values: 3"; running the same command again (result reused) prints "non-finite input values: 0" for the identical input file.
CALLER: src/Starcross.Cli/Program.Debayer.cs, DebayerRun (line 98 calls PrintDebayer with the report).
EXPECTED: The per-light report should not assert a different non-finite count for the same input depending on whether the result was processed or reused.
ACTUAL: Reused results are constructed with `NonFiniteCount` hardcoded to 0 (Debayerer.TryReuse, Debayerer.cs:259), and this line prints that value unconditionally for every processed/reused/passed-on light.
```

## src/Starcross.Cli/Program.Histogram.cs lines 1-300

Checked: src/Starcross.Cli/Program.Histogram.cs lines 1-300 @ 72977fc06244b292cfd74f515d9bcdc90212df2b
2026-12-20 05:19, qwen3.8:27b, commit cef9b7df, 3.1 min, 0 reported

## src/Starcross.Cli/Program.Histogram.cs lines 301-326

Checked: src/Starcross.Cli/Program.Histogram.cs lines 301-326 @ 72977fc06244b292cfd74f515d9bcdc90212df2b
2026-12-20 05:21, qwen3.8:27b, commit cef9b7df, 1.5 min, 0 reported

## src/Starcross.Cli/Program.Calibrate.cs

Checked: src/Starcross.Cli/Program.Calibrate.cs @ d4d07e5ef080fd06ba77dc32aa028d4e1c6283a2
2026-12-20 05:25, qwen3.8:27b, commit cef9b7df, 4.2 min, 1 reported

### Q-122

```text
SUMMARY: When a project builds two masters of the same type and one frame is rejected from one of them, the report also claims a frame was rejected from the other master, whose folder actually lost nothing.
METHOD: PrintCalibrationMasterType
LINE: var excluded = report.FramesExcluded.Count(e => pathsOf(type).Contains(e.Path));
INPUT: A project with two dark groups (e.g. two dark folders of different exposures, which the planner treats as separate groups and Calibrator builds as two masters, as OutputFor's name-disambiguation for a second same-type master supports). Exactly one dark frame in the first folder is rejected while building that master (e.g. its size does not match the reference light, so FrameSetLoader puts it in set.Excluded and BuildAndRecordMaster adds it to state.ExcludedByType[Dark]); every frame in the second folder is usable. Then run `starcross calibrate run <project>.starcross`.
CALLER: PrintCalibration (src/Starcross.Cli/Program.Calibrate.cs, line 126) passes the report into PrintCalibrationMasterType for each master; the report's FramesExcluded is built by BuildReport in src/Starcross.Calibration/Calibrator.cs (line 649) by combining the excluded lists of all groups of the same type into one list (allExcluded), so the per-master split is gone by the time it reaches this method.
EXPECTED: Each master's line reports only the frames excluded from that master: the first dark's line says "1 excluded" and the second dark's line says "0 excluded".
ACTUAL: The count is computed over the whole same-type list and never depends on the master being printed, so both dark lines print "1 excluded", falsely attributing the rejected frame to the master whose folder lost none.
```

## src/Starcross.Cli/Program.Settings.cs lines 1-300

Checked: src/Starcross.Cli/Program.Settings.cs lines 1-300 @ cdb5fe271d5ff0eb5b6d6edc8be0839dd35e1b11
2026-12-20 05:29, qwen3.8:27b, commit cef9b7df, 3.9 min, 0 reported

## src/Starcross.Cli/Program.Settings.cs lines 301-429

Checked: src/Starcross.Cli/Program.Settings.cs lines 301-429 @ cdb5fe271d5ff0eb5b6d6edc8be0839dd35e1b11
2026-12-20 05:33, qwen3.8:27b, commit cef9b7df, 4.2 min, 3 reported

### Q-123

```text
SUMMARY: You set the noise amount with the accepted spelling "denoise.colour" and the command succeeds, but the value is never used — later reads show the built-in value and a warning that the project holds an unknown setting.
METHOD: SetProject
LINE: var changed = project.Settings.With(key, SettingsMapper.ToJson(key, value));
INPUT: `starcross settings set --project p.star denoise.colour 0.5` on a project whose denoise.color is not 0.5, then `starcross settings get --project p.star denoise.color`
CALLER: Program.BuildSettingsCommand (the set action at src/Starcross.Cli/Program.Settings.cs:41) passes the typed key straight to SetProject
EXPECTED: The value is stored under the canonical key denoise.color (the parser canonicalizes the spelling in SettingsMapper.ToJson) and `settings get --project p.star denoise.color` prints 0.5 (project)
ACTUAL: Exit code 0; the entry is stored under "denoise.colour"; the resolver looks up "denoise.color", finds nothing, and uses the built-in value, so `settings get` prints the built-in value with "(built-in)" and a warning: "The project holds a setting this version does not know (denoise.colour); it is kept and not used."
```

### Q-124

```text
SUMMARY: A default saved under the accepted spelling "denoise.colour" is silently skipped, and if it is your only default the command falsely claims the project already holds your defaults.
METHOD: ApplyDefaults
LINE: var defaults = services.Preferences.Defaults.Values.Where(v => SettingCatalog.Find(v.Key) is not null && v.Key != ReferenceKey).ToList();
INPUT: `starcross settings set denoise.colour 0.5` (PreferenceEditor.Set stores the default under the raw key "denoise.colour"), then `starcross settings apply-defaults p.star --yes` on a project whose denoise.color is not 0.5, with no other defaults set
CALLER: Program.BuildSettingsCommand (the apply-defaults action at src/Starcross.Cli/Program.Settings.cs:62) calls ApplyDefaults(services, "p.star", true, paths)
EXPECTED: The default is copied into the project (denoise.color becomes 0.5) or the command names it; the value was accepted as a default minutes earlier
ACTUAL: SettingCatalog.Find("denoise.colour") returns null (ordinal compare), so the default is filtered out; `changes` is empty and the command prints "The project already holds your defaults; nothing to change." leaving the project unchanged
```

### Q-125

```text
SUMMARY: When the project file cannot be written, the failure is reported as if the light files could not be read.
METHOD: SetProject
LINE: Console.Error.WriteLine($"error: the lights cannot be read. {ex.Message}");
INPUT: Make the project file read-only (`attrib +R p.star`), then `starcross settings set --project p.star calibration.kappa 4`
CALLER: Program.BuildSettingsCommand (the set action at src/Starcross.Cli/Program.Settings.cs:41) calls SetProject, which reaches the save via SaveProject → StoreProject → ProjectFile.Save
EXPECTED: An error saying the project file could not be saved, with exit code 1
ACTUAL: The write raises UnauthorizedAccessException, caught by this clause, and the user sees "error: the lights cannot be read. Access to the path '...p.star' is denied." although no light was being read — the save failed
```

## src/Starcross.Cli/Program.Stretch.cs

Checked: src/Starcross.Cli/Program.Stretch.cs @ 07d7a15f75dad724cb163854b78b06dff942992b
2026-12-20 05:41, qwen3.8:27b, commit cef9b7df, 8 min, 2 reported

### Q-126

```text
SUMMARY: When the project's saved denoise strengths are 0, `stretch run` stretches the pre-denoise image even with `--denoise`, and tells the user to "Add --denoise (or turn denoise.enabled on)" — both already done, and neither helps
METHOD: CollectStretchNotices
LINE: `notices.Add("A current noise-reduced image exists but noise reduction is off, so the image before noise reduction is stretched. Add --denoise (or turn denoise.enabled on) to stretch the noise-reduced image.");`
INPUT: A project whose denoise stage produced a current `denoise/denoise.fits` (e.g. after `starcross denoise run proj`), whose saved denoise settings now have zero strengths (e.g. `starcross settings set denoise.brightness 0 denoise.color 0`), then `starcross stretch run proj --denoise`
CALLER: the `SetAction` lambda in `BuildStretchRunCommand` (src/Starcross.Cli/Program.Stretch.cs), which passes the saved settings and the `--denoise` flag through `StretchRun` (line 117 forces only `denoise.enabled=true`) into `CollectStretchNotices`
EXPECTED: Since a current noise-reduced image exists, `--denoise` ("Stretch the noise-reduced image when there is a current one") should stretch it, or the message should name the actual blocker — that the saved denoise strengths are 0 and must be raised
ACTUAL: `DenoiseOptions.IsNeeded` is `Enabled && (Brightness > 0 || Color > 0)` (specs/021: "Both strengths zero: treated as off"), so `StageInputs.UsesDenoise` refuses the saved result and the linear image is stretched; the branch-2 notice then advises "Add --denoise (or turn denoise.enabled on)" — the flag is already passed and the program already forces `denoise.enabled` on, so following the advice changes nothing, and the zero strengths that actually block reuse are never mentioned. (Contrast `--sharpen`, whose `UsesSharpen` path explicitly bypasses the zero-strength settings.)
```

### Q-127

```text
SUMMARY: A project that holds a setting this version does not know shows the same "setting is kept and not used" warning printed twice on `stretch run`, while every other command prints it once
METHOD: StretchRun
LINE: `if (!TryPrepareProjectStage(file, requestedDevice, useCpu, given, needsReference: false, null, out var stage, out var exitCode, listLights: false))`
INPUT: A project file with a saved setting key this version's catalog does not know (e.g. `stretch.toneCurve` from a newer build), then `starcross stretch run proj`
CALLER: the `SetAction` lambda in `BuildStretchRunCommand` (src/Starcross.Cli/Program.Stretch.cs): it calls `ResolveStretch` (line 99 → `ResolveSettings`, which resolves the settings and prints the warnings), and then `StretchRun`, whose `TryPrepareProjectStage` (src/Starcross.Cli/Program.Backend.cs:159) calls `ResolveSettings` again on the same saved settings
EXPECTED: The warning "The project holds a setting this version does not know (stretch.toneCurve); it is kept and not used." appears once
ACTUAL: It appears twice — `SettingsResolver.Resolve` recomputes the same "unused saved settings" warnings on each of the two resolutions, and each `ResolveSettings` call (src/Starcross.Cli/Program.SettingsSupport.cs:137) prints them, so the user sees the identical warning line twice where the stack/sharpen/denoise commands, which resolve only once, show it once
```

## src/Starcross.Pipeline/MosaicPanelRunner.cs lines 1-300

Checked: src/Starcross.Pipeline/MosaicPanelRunner.cs lines 1-300 @ dad029dd8182543fad37c662725a063c1c8d353c
2026-12-20 05:47, qwen3.8:27b, commit cef9b7df, 5.3 min, 3 reported

### Q-128

```text
SUMMARY: After turning gradient removal off with `--no-gradient`, the mosaic the user gets still has the previously removed sky gradient baked in, instead of being built from the plain stacked panels.
METHOD: RunPanelProjects
LINE: `            var imagePath = File.Exists(gradientPaths.ImageFile) ? gradientPaths.ImageFile : stackPaths.ImageFile;`
INPUT: A two-folder (two-panel) project that was run once with the default gradient settings, so each panel's working folder holds `stacked/stack.fits`, `stacked/stack.count.fits` and `gradient/gradient.fits`; then the user re-runs the same project with `--no-gradient` (gradient stage off) and no other change.
CALLER: src/Starcross.Pipeline/PipelineRunner.cs, AcquireAndRun (calls MosaicPanelRunner.TryRun, which calls RunPanelProjects, with the options carrying Gradient.Enabled = false)
EXPECTED: With the gradient stage NotNeeded this run, each panel is combined from its linear stacked image (`stacked/stack.fits`), so the mosaic is recombined without sky removal and reported as a new result.
ACTUAL: The check is `File.Exists` on the left-over `gradient/gradient.fits` from the earlier run, so that stale sky-removed image is passed to MosaicBuilder as the panel image; the files then match the saved mosaic manifest exactly, the mosaic is returned as Reused, and the run reports a mosaic with the old sky removal even though the user explicitly switched the stage off (or, if any other mosaic setting was also changed, it is recombined from the stale sky-removed panels).
```

### Q-129

```text
SUMMARY: Re-running a mosaic project that needs no work reports the stack stage as "ran" instead of "reused", so the summary counts a stage that did nothing as work done.
METHOD: TryRun
LINE: `        outcomes.Add(new StageOutcome("stack", StageState.Ran, panelInputs.Count, 0, clock.Elapsed, combineReport.Message) { Details = panelLines });`
INPUT: A mosaic project whose previous full run succeeded; the user runs the pipeline again with no new lights and no setting changes.
CALLER: src/Starcross.Pipeline/PipelineRunner.cs, AcquireAndRun (calls MosaicPanelRunner.TryRun)
EXPECTED: MosaicBuilder finds the saved combined image current and returns MosaicResult.Reused, so the "stack" outcome is reported with StageState.Reused, as a reused stage is reported in an ordinary run.
ACTUAL: The outcome is hardcoded to StageState.Ran regardless of combineReport.Result, so the report says the stack stage ran (with the run's elapsed time attributed to it) and the summary line reads "1 stages ran, 0 reused" although nothing was recombined.
```

### Q-130

```text
SUMMARY: Asking to start a mosaic run from the "stretch" stage with a capital letter (`--from Stretch`) runs the entire pipeline instead of just that stage.
METHOD: TryGetMosaicStageBounds
LINE: `            : Enumerable.Range(0, stages.Count).FirstOrDefault(i => stages[i].Name == options.StartFrom, 0);`
INPUT: A project with two or more lights folders; the user runs the pipeline with `--from Stretch` — a spelling the option validation accepts, since PipelineOptionsExtensions.Validate and RunPlanner.FindIndex both match stage names OrdinalIgnoreCase.
CALLER: src/Starcross.Pipeline/PipelineRunner.cs, AcquireAndRun (calls MosaicPanelRunner.TryRun, which calls TryGetMosaicStageBounds with options.StartFrom = "Stretch")
EXPECTED: The run starts at the stretch stage as elsewhere: earlier stages are left out and their saved results are used, the same result the lowercase `--from stretch` or a non-mosaic project gets.
ACTUAL: The ordinal `==` finds no match, so startIndex falls back to 0 and stopIndex to the last stage; the boundary check `startIndex <= stackIndex && stopIndex >= stackIndex` then passes, and the mosaic path takes over — every panel is run from the beginning (re-running the earlier stages when their saved results are out of date), the panels are recombined, and all post-stack stages run.
```

## src/Starcross.Pipeline/MosaicPanelRunner.cs lines 301-319

Checked: src/Starcross.Pipeline/MosaicPanelRunner.cs lines 301-319 @ dad029dd8182543fad37c662725a063c1c8d353c
2026-12-20 05:54, qwen3.8:27b, commit cef9b7df, 7.6 min, 0 reported

## src/Starcross.Pipeline/CpuEstimator.cs lines 1-300

Checked: src/Starcross.Pipeline/CpuEstimator.cs lines 1-300 @ 487df6d86e36379e1ad5b7d947f7efe810a78556
2026-12-20 06:02, qwen3.8:27b, commit cef9b7df, 7.9 min, 0 reported

## src/Starcross.Pipeline/CpuEstimator.cs lines 301-395

Checked: src/Starcross.Pipeline/CpuEstimator.cs lines 301-395 @ 487df6d86e36379e1ad5b7d947f7efe810a78556
2026-12-20 06:06, qwen3.8:27b, commit cef9b7df, 3.4 min, 0 reported

## src/Starcross.Cli/Program.Solve.cs lines 1-300

Checked: src/Starcross.Cli/Program.Solve.cs lines 1-300 @ a51f35a4a334105f71f21f4cc55905fa43b8c9d6
2026-12-20 06:09, qwen3.8:27b, commit cef9b7df, 3 min, 0 reported

## src/Starcross.Cli/Program.Solve.cs lines 301-305

Checked: src/Starcross.Cli/Program.Solve.cs lines 301-305 @ a51f35a4a334105f71f21f4cc55905fa43b8c9d6
2026-12-20 06:10, qwen3.8:27b, commit cef9b7df, 1.1 min, 0 reported

## src/Starcross.Cli/Program.Denoise.cs

Checked: src/Starcross.Cli/Program.Denoise.cs @ 3cfa81d270e0467781975f8854b1fcb02d9717fb
2026-12-20 06:14, qwen3.8:27b, commit cef9b7df, 4 min, 2 reported

### Q-131

```text
SUMMARY: when both color options are on the command line, the value typed for the documented --color flag is silently ignored and the hidden legacy --colour value is used instead, no matter which one was typed last
METHOD: BuildDenoiseRunCommand
LINE:                 (legacyColor, "denoise.color", () => Invariant(result.GetValue(legacyColor))),
INPUT: `starcross denoise run myproject.starcross --colour 0.9 --color 0.2` on a project that already has a linear image built
CALLER: the SetAction in Program.Denoise.cs (line 67) feeds both options to GivenSettings in src/Starcross.Cli/Program.SettingsSupport.cs (line 19), which groups them under the one key "denoise.color" and takes `g.Last()`
EXPECTED: the value of the last flag the user typed, the documented --color 0.2, is used as the color strength
ACTUAL: the array order puts legacyColor after color, so the group's Last() is always the hidden --colour entry: color strength 0.9 is applied and reported, and the 0.2 the user typed for --color is dropped even though it was specified last
```

### Q-132

```text
SUMMARY: after a GPU failure of `starcross denoise run --rebuild`, the failure advice tells the user to "leave out --rebuild and --rebuild-from", but this command has no --rebuild-from option to leave out
METHOD: DenoiseRun
LINE:                 SayHowToContinue(cpu, requestedDevice, rebuild);
INPUT: `starcross denoise run myproject.starcross --rebuild` on a machine where the graphics card fails (for example a broken --device), so Denoiser.Run returns a report with GpuError set
CALLER: the execute lambda in Program.Denoise.cs (line 119) calls SayHowToContinue, which prints ContinueAdvice from src/Starcross.Cli/Program.Backend.cs (line 261)
EXPECTED: the advice names only the rebuild flag this command actually has: leave out --rebuild
ACTUAL: the printed advice says "Leave out --rebuild and --rebuild-from, which would redo finished work.", directing the user to drop a flag `starcross denoise run` does not accept
```

## src/Starcross.Cli/Program.Asteroid.cs

Checked: src/Starcross.Cli/Program.Asteroid.cs @ 3598aa1dc1b993044422408d9b3d566b230b01d4
2026-12-20 06:17, qwen3.8:27b, commit cef9b7df, 2.9 min, 2 reported

### Q-133

```text
SUMMARY: A corrupt or hand-edited project file passed to `asteroid export` crashes with an unhandled exception instead of printing a clean error message.
METHOD: the export command action in `BuildAsteroidExportCommand`
LINE: `var project = ReadFromCopies(ProjectFile.Open(projectPath).Project);`
INPUT: a `.starcross` project file that `ProjectFile.Open` rejects (e.g. hand-edited into an invalid state), passed as the `project` argument to `starcross asteroid export <file> --output out`.
CALLER: Program.Asteroid.cs, `BuildAsteroidExportCommand` (the `command.SetAction` lambda), which receives the path from the command line.
EXPECTED: a clean "error: ..." message and a non-zero exit code — exactly what `RunAsteroidCommand` produces for the identical failure, since it calls the same `ProjectFile.Open(file)` (line 70) inside a try whose catch (line 114) includes `ProjectFileException` and `IOException`.
ACTUAL: this `ProjectFile.Open`/`ReadFromCopies` call is outside any try/catch in the export action (the `try` at line 170 starts after it), so the thrown `ProjectFileException`/`IOException` escapes as an unhandled exception — a stack-trace crash, not a friendly error.
```

### Q-134

```text
SUMMARY: `asteroid export` with an `--output` path it cannot write (an existing directory or a read-only location) crashes with an unhandled `IOException` instead of a clean error.
METHOD: the export command action in `BuildAsteroidExportCommand`
LINE: `catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)`
INPUT: `starcross asteroid export proj --output <an existing directory>` (or a read-only path), with a valid manifest present.
CALLER: Program.Asteroid.cs, `BuildAsteroidExportCommand` (the `command.SetAction` lambda), which passes the output path to `AstrometryExporter.Export`.
EXPECTED: a clean "error: ..." message and non-zero exit — the report write failing to open is a handled failure, and the run command's catch list (line 114) already treats `IOException` as one.
ACTUAL: opening the report file for writing fails with an `IOException` (or `DirectoryNotFoundException`, a subclass of `IOException`), which is not in the `ArgumentException or InvalidOperationException` filter, so it propagates out of the action as an unhandled exception.

I did not report the `"1 aligned lights"` pluralization at line 132 or the unguarded `HasWcs=false` export: the former is a style point, and for the latter I could not confirm what `AstrometryExporter.Export` actually does without reading it (outside the file budget), so I can't show a concrete, certain outcome.
```

## src/Starcross.Sharpen/AutoSharpener.cs

Checked: src/Starcross.Sharpen/AutoSharpener.cs @ 4cab667f47ec4cfc648249650baefa5af933a9cd
2026-12-20 06:25, qwen3.8:27b, commit cef9b7df, 7.8 min, 0 reported

## src/Starcross.Core/Projects/ProjectEdits.cs lines 1-300

Checked: src/Starcross.Core/Projects/ProjectEdits.cs lines 1-300 @ 23b1dc7e1f9c296e56a5afd1cc163e2e413d1702
2026-12-20 06:31, qwen3.8:27b, commit cef9b7df, 5.4 min, 3 reported

### Q-135

```text
SUMMARY: A file whose stored path uses forward slashes is silently left in the project when "Remove folder" is applied to its folder, and "Restore folder" cannot bring it back.
METHOD: RemoveFolder
LINE: `return Remove(project, [.. project.Files.Select(f => f.Path).Where(f => Below(f, path))]);`
INPUT: A project file containing `"path": "C:/Data/IMG_001.FITS"` (fully qualified with forward slashes; `PortablePaths.Resolve` passes fully qualified paths through unchanged and `Validated` accepts them, so it loads as-is). Then the user removes that file's folder from the project.
CALLER: ProjectCommands.cs, case `ProjectCommandId.RemoveFromFolder` (line 260): `folders = files.Select(f => Path.GetDirectoryName(f)!)` yields `"C:/Data"`, passed to `ProjectEdits.RemoveFolder`.
EXPECTED: The file is taken out of the project and recorded in `Removed`, per the method's contract.
ACTUAL: `Folder()` normalizes the argument to `C:\Data` and `Below` (line 300) tests `path.StartsWith("C:\Data\")`; `"C:/Data/IMG_001.FITS"` does not start with `"C:\Data\"`, so the file does not match, is never removed, and the command appears to do nothing for it. `RestoreFolder` (line 125) uses the same `Below` and fails the same way, so the file cannot be brought back by the folder either.
```

### Q-136

```text
SUMMARY: If the project file's `panels.next` is at or below an existing panel number, "New panel" puts the lights into an existing panel and leaves two panels with the same number in the list.
METHOD: MoveToNewPanel
LINE: `var number = project.NextPanelNumber;`
INPUT: A project file with panels 1 and 2 and `panels.next` = 1 (hand-edited; `ProjectFileFormat.Read` line 318 reads `next` without checking it against the list, and `Validated` does not check panels). Then the user moves some lights to a new panel.
CALLER: ProjectCommands.cs, the `Command_NewPanel` choice at line 346: `ProjectEdits.MoveToNewPanel(p, files)`.
EXPECTED: A new panel (number 3) is created, the lights are placed in it, and `NextPanelNumber` becomes 4, as `ApplyRunPanels` (line 287) maintains with `Math.Max`.
ACTUAL: `number` is 1, so `Panels` gains a second entry numbered 1 and `MoveToPanel` accepts the move because a panel 1 already exists: the lights go into the old panel 1 and the panel list shows "1" twice. The desync then poisons the next run: `ApplyRunPanels`'s `project.Panels.ToDictionary(p => p.Number)` (line 277) throws `ArgumentException` on the duplicate key.
```

### Q-137

```text
SUMMARY: A run panel reported with a non-finite center marks the panel as solved and makes the project file impossible to save.
METHOD: ApplyRunPanels
LINE: `panels[panel.Number] = panel is { Ra: { } ra, Dec: { } dec } ? known with { Ra = ra, Dec = dec, Solved = true } : known;`
INPUT: `ApplyRunPanels(project, [new RunPanel(1, ["C:/Data/IMG_001.FITS"], double.NaN, double.NaN)])` — a panel the run reports as solved with a non-finite center; `null` is the only represented "not solved" state, so a non-finite value is stored unchecked.
CALLER: RunOrchestrator.cs:273 — `_environment.Projects.Edit(view, p => ProjectEdits.ApplyRunPanels(p, [.. panels.Select(g => g.ToRunPanel())]))`, where `ToRunPanel()` (Pipeline/Models.cs:105) passes the run's `Ra`/`Dec` straight through.
EXPECTED: A non-finite center is treated as not solved, as the file format's own validator does for correction values on load (`double.IsFinite` in `ProjectFileFormat.Checked`), leaving the document savable.
ACTUAL: The panel is stored with `Ra = NaN` and `Solved = true`; the next save throws, because `ProjectFileFormat.Write` assigns the double into the JSON (`entry["ra"] = ra`) and System.Text.Json raises `FormatException` for NaN, so the project file can no longer be written and the run's results are lost.
```

## src/Starcross.Core/Projects/ProjectEdits.cs lines 301-301

Checked: src/Starcross.Core/Projects/ProjectEdits.cs lines 301-301 @ 23b1dc7e1f9c296e56a5afd1cc163e2e413d1702
2026-12-20 06:31, qwen3.8:27b, commit cef9b7df, 0.2 min, 0 reported

## src/Starcross.Cli/Program.Gradient.cs

Not checked, to be tried again: 2026-12-20 06:42, qwen3.8:27b, commit cef9b7df, 11 min

```text
API Error: 500 no user query found in messages. This is a server-side issue, usually temporary — try again in a moment. If it persists, check your inference gateway (localhost:11434).
```

## src/Starcross.Cli/Program.Adjust.cs lines 1-300

Checked: src/Starcross.Cli/Program.Adjust.cs lines 1-300 @ e27cbce00232cd83fc75fbaa123393061b8a65ac
2026-12-20 06:47, qwen3.8:27b, commit cef9b7df, 5.1 min, 0 reported

## src/Starcross.Cli/Program.Adjust.cs lines 301-348

Checked: src/Starcross.Cli/Program.Adjust.cs lines 301-348 @ e27cbce00232cd83fc75fbaa123393061b8a65ac
2026-12-20 06:48, qwen3.8:27b, commit cef9b7df, 0.9 min, 0 reported

## src/Starcross.Cli/Program.Backend.cs

Checked: src/Starcross.Cli/Program.Backend.cs @ 5ed596796844af87415b018c3fe243e13ad55df3
2026-12-20 06:51, qwen3.8:27b, commit cef9b7df, 2.9 min, 1 reported

### Q-138

```text
SUMMARY: Running a stage command on a project whose light files are all missing crashes with an unhandled exception instead of showing a clean error message and exit code.
METHOD: TryPrepareProjectStage
LINE:             catch (Exception ex) when (ex is DirectoryNotFoundException or UnauthorizedAccessException or IOException)
INPUT: A project whose lights folder lists one or more light files but none of those files is present on disk (for example the files were deleted, or the drive holding them was unmounted); then run a stage command that lists lights, such as `starcross align run <project-file>`.
CALLER: src/Starcross.Cli/Program.Align.cs, method AlignRun (calls TryPrepareProjectStage at line 66).
EXPECTED: StageInputs.ListLights throws System.IO.FileNotFoundException for the "every light file is missing" case; TryPrepareProjectStage should catch it the way it catches DirectoryNotFoundException, UnauthorizedAccessException and IOException, print "error: the lights cannot be read." to stderr, and return exit code 1.
ACTUAL: System.IO.FileNotFoundException inherits from FileLoadException (a SystemException), not from IOException, so it does not match the `ex is DirectoryNotFoundException or UnauthorizedAccessException or IOException` filter. It is not caught and escapes TryPrepareProjectStage and its callers (no file under src/Starcross.Cli references FileNotFoundException), so the process dies with an unhandled-exception stack trace instead of the clean error and the intended exit code.
```

## src/Starcross.Cli/Program.Cosmetic.cs

Checked: src/Starcross.Cli/Program.Cosmetic.cs @ d7a9cd962b1da86ccb0e3084ba90e8554126e90f
2026-12-20 06:55, qwen3.8:27b, commit cef9b7df, 4.1 min, 0 reported

## src/Starcross.Stretch/StarMaskBuilder.cs lines 1-300

Checked: src/Starcross.Stretch/StarMaskBuilder.cs lines 1-300 @ 36373700534d1df8e9957f1983f7541ffec622dd
2026-12-20 07:01, qwen3.8:27b, commit cef9b7df, 5.8 min, 0 reported

## src/Starcross.Stretch/StarMaskBuilder.cs lines 301-469

Checked: src/Starcross.Stretch/StarMaskBuilder.cs lines 301-469 @ 36373700534d1df8e9957f1983f7541ffec622dd
2026-12-20 07:06, qwen3.8:27b, commit cef9b7df, 5.3 min, 1 reported

### Q-139

```text
SUMMARY: On an image whose star-top-hat sample values are near the largest floats, star detection silently finds no stars at all instead of finding them
METHOD: Median
LINE: return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2f;
INPUT: an image (via the public entry Build) whose wide top-hat `Sample` keeps two finite values of 2e38f, e.g. a hand-edited single-plane image with values around 2×10^38; `Sample` admits them (they are finite) and `Median` gets an even-length sample whose two middle values are 2e38f and 2e38f
CALLER: src/Starcross.Stretch/StarMaskBuilder.cs, Seeds (line 384, `var median = Median(sample);`; LocalBackground line 88 does the same with rise samples)
EXPECTED: the median of [2e38f, 2e38f] is 2e38f, a finite float, giving a finite sigma and threshold so stars above it are marked
ACTUAL: `2e38f + 2e38f` overflows to +Infinity, so the median is +Infinity; in Seeds `sigma` and `threshold` become +Infinity, `rise > threshold` is never true, no seeds are kept, and the user gets Count = 0 and an all-zero mask (no star reduction at all), while the identical image with every value divided by 10 is processed normally
```

## src/Starcross.Cli/Program.Sharpen.cs

Checked: src/Starcross.Cli/Program.Sharpen.cs @ 8c1db4235d3d1bcc8609457610a6eb162eeb4e45
2026-12-20 07:10, qwen3.8:27b, commit cef9b7df, 3.4 min, 1 reported

### Q-140

```text
SUMMARY: With the sharpen section switched off in the settings, the command tells the user their strengths are 0 and does nothing, even though they explicitly asked for non-zero sharpening.
METHOD: SharpenRun
LINE:         if (!options.IsNeeded)
INPUT: A project whose saved settings have `sharpen.enabled = false` (e.g. set with `starcross settings set sharpen.enabled false`), then running `starcross sharpen run myproject.starcross --deconvolution 0.5`.
CALLER: src/Starcross.Cli/Program.Sharpen.cs, BuildSharpenRunCommand (the `sharpen run` command's action, which passes the typed option into SharpenRun; the resolver then builds SharpenOptions with Enabled=false from the saved setting and Deconvolution=0.5 from the typed option).
EXPECTED: The explicit stage command performs the sharpening, as its sibling does for a switched-off section (Program.Denoise.cs line 84 forces `WithEnabled(true)` before checking `IsNeeded`); if refusing is intended, it should say the real cause, "sharpening is switched off" — the wording used by SharpenStage.Check (SharpenStage.cs lines 26–28) and Sharpener.Run's Skipped result — rather than claiming the strengths are zero.
ACTUAL: `IsNeeded` is `Enabled && (Deconvolution > 0 || Amount > 0)`, so the false `Enabled` makes the check at Program.Sharpen.cs:78 exit early and print "Deconvolution and sharpening are both 0: nothing to do." — a false statement, since the user just typed `--deconvolution 0.5` — with exit code 0, no mention of the switch that is the actual cause, and no sharpened image.
```

## src/Starcross.App.Core/Catalog/ColumnFilterViewModel.cs lines 1-300

Checked: src/Starcross.App.Core/Catalog/ColumnFilterViewModel.cs lines 1-300 @ f101b53c48c444ed1c7ff5a2fb523f4d7e81e269
2026-12-20 07:16, qwen3.8:27b, commit cef9b7df, 6.8 min, 2 reported

### Q-141

```text
SUMMARY: After clicking "Select all" when nothing is ticked, every value and "(Blanks)" gets ticked but the "Select all" box is left showing "partially selected", and clicking it again unticks everything.
METHOD: SelectAll (setter, with SyncSelectAllState)
LINE: `_includeBlanks = isChecked;`
INPUT: A column with three distinct values (e.g. Camera "ASI294", "QHY268", "ZWO") plus some blank rows. In the flyout, untick all three values and the "(Blanks)" box (the Select all box is now unchecked), then click "Select all" once.
CALLER: the `SelectAllCheckBox` binding `IsChecked="{x:Bind ViewModel.SelectAll, Mode=TwoWay}"` in src/Starcross.App/Views/ColumnFilterFlyout.xaml (user click), state then applied via `OnApply` in src/Starcross.App/Views/ColumnFilterFlyout.xaml.cs
EXPECTED: all three values and "(Blanks)" become ticked and the "Select all" box ends up checked, because 4 of 4 are selected.
ACTUAL: the box ends up indeterminate ("partially selected"). Ticking each item fires `SyncSelectAllState()` while `_includeBlanks` is still false, so the last sync saw 3 of 4 selected and set `SelectAll` to null; `_includeBlanks` is then set to true afterwards with no final sync. A second click on the indeterminate box (indeterminate → unchecked) unticks all values and "(Blanks)", so the user who clicked "Select all" ends up with nothing selected.
```

### Q-142

```text
SUMMARY: In a German-locale install, the StarCount filter list shows "1234" while the table row shows "1.234", and typing "1.234" (what the table shows) into the value search finds nothing.
METHOD: DisplayOf
LINE: `_ => null,`
INPUT: a frame with StarCount = 1234, user region de-DE; open the StarCount column filter and type "1.234" into the "Search values..." box.
CALLER: `CreateAsync` in the same file (calls `DisplayOf(columnId, val, vm.Culture)` when building each item), shown in the `ValuesListView` and filtered through the `SearchText` setter in ColumnFilterFlyout.xaml
EXPECTED: the list entry reads "1.234", the way the table row writes it (`StarCountText` goes through `FrameValueText.Count(stars, culture)`, which uses regional digit grouping, per SG-7.12), and the search for "1.234" matches it.
ACTUAL: `DisplayOf` has no case for integer columns, so the raw database text "1234" is shown and only a search for "1234" matches; the number as displayed in the table cannot be found.
```

## src/Starcross.App.Core/Catalog/ColumnFilterViewModel.cs lines 301-302

Checked: src/Starcross.App.Core/Catalog/ColumnFilterViewModel.cs lines 301-302 @ f101b53c48c444ed1c7ff5a2fb523f4d7e81e269
2026-12-20 07:17, qwen3.8:27b, commit cef9b7df, 0.2 min, 0 reported

## src/Starcross.App.Core/Projects/ProjectStepGraphFactory.cs

Checked: src/Starcross.App.Core/Projects/ProjectStepGraphFactory.cs @ c3947bac89500087db73b6e4e323f1ad91290c7e
2026-12-20 07:19, qwen3.8:27b, commit cef9b7df, 2.7 min, 1 reported

### Q-143

```text
SUMMARY: On a project that was never stretched, if the project's folder in the working folder cannot be created, looking up export metadata crashes with an unhandled exception instead of falling back to the project name.
METHOD: MetadataOf
LINE: var image = StretchPaths.For(project).ImageFile;
INPUT: A project with no stretched image yet (no stretch.fits), and its project folder in the working folder cannot be created — e.g. <working folder>\<project id> exists as a regular file instead of a folder. Then the user exports a picture and the () => MetadataOf(project) delegate is invoked for project metadata.
CALLER: ProjectStepGraphFactory.Build (this file), which passes () => MetadataOf(project) into ExportStepViewModel at line 170
EXPECTED: stretch.fits is missing, so the lookup takes the fallback at lines 238–241 and returns title-only metadata (new ExportMetadata { Title = project.Name }), the same result it gives when the folder exists and the file is absent.
ACTUAL: StretchPaths.For throws StretchException — documented in StretchPaths.cs: "The working folder cannot be created or written" — before the File.Exists fallback can run. That exception type is outside the export source's documented ExportException failure channel (RowSources.cs), so it escapes the metadata lookup and the export fails with an unhandled exception instead of degrading to title-only metadata. The same file already uses the non-throwing form new StretchPaths(Path.Combine(WorkingFolder.Root, project.Id.ToString("D"))) in four other places (lines 84, 100, 164, 221), so the fallback at line 238 is unreachable exactly in the state the fallback is meant to cover.
```

## src/Starcross.Compute/Reference/GhsPassReference.cs

Checked: src/Starcross.Compute/Reference/GhsPassReference.cs @ 9a0f790e9a1dcabf5dfe2e9b2edb0c1268e0bef3
2026-12-20 07:27, qwen3.8:27b, commit cef9b7df, 7.3 min, 1 reported

### Q-144

```text
SUMMARY: In a Color-mode (or color-blended) GHS pass, near-black pixels with luminance between ~1e-7 and 1e-6 come out up to ~17x brighter when the pass runs on the CPU reference than the spec and the GPU produce for the same image.
METHOD: Run
LINE: `var scale = z > 1e-7 ? tz / z : 1.0;`
INPUT: A 3-channel image with one pixel R = 0.000004, G = 0, B = 0 (luminance z = 0.2126 * 4e-6 ≈ 8.5e-7), with a pass of kind = GeneralizedHyperbolic (0), stretchFactor = 4, b = 1, sp = 0.01, lp = 0.0, hp = 1.0, invert = false, colorMode = Color (4), clipType = RgbBlend (0), colorBlend = 1.0, channel = 0.
CALLER: GhsPassApplier.ApplyPass in src/Starcross.Stretch/GhsPassApplier.cs (via BuiltInOperations.GhsPass and CpuReferenceBackend.RunTile for the CPU backend; the same op is compared against the GPU in tests/Starcross.Compute.Gpu.Tests/GhsPassGpuTests.cs).
EXPECTED: The documented contract (specs/037-ghs-interactive-stretch/research.md R2: scale (R, G, B) by tz / z "when z > 1e-6") and the GPU shader (GhsPassShader.cs line 77, `z > 1e-6f`) both use z = 8.5e-7 <= 1e-6, so scale must be 1.0 and the output R must be the untouched 4e-6.
ACTUAL: The reference tests z > 1e-7, so it applies scale = tz / z. For this pass tz ≈ 1.45e-5, giving scale ≈ 17.1 and output R ≈ 6.8e-5 — a ~17x brighter pixel, a difference of ~6.4e-5, far outside the op's declared tolerance (1e-5), so the CPU reference and the GPU disagree on this pixel.
```

## src/Starcross.Cli/Program.Diagnostics.cs

Checked: src/Starcross.Cli/Program.Diagnostics.cs @ a4839ee612a18aef18082a9fd52870d9be29f170
2026-12-20 07:34, qwen3.8:27b, commit cef9b7df, 7.1 min, 1 reported

### Q-145

```text
SUMMARY: A name given on the command line with `--name=value` (or `--NAME`) is never registered for redaction, so it stays in the support bundle, while the equivalent `--name value` form is replaced by a placeholder.
METHOD: RegisterNames
LINE: if (args[i] == "--name" && i + 1 < args.Count)
INPUT: from `C:\pics` containing `M51.fits`, run `starcross export C:\pics\M51.fits --name=MyNightSky --formats png` with `C:\pics` made read-only (the export fails with "Access to the path 'C:\pics\MyNightSky.png' is denied.", which is logged), then run `starcross logs bundle C:\support.zip`
CALLER: Main in src/Starcross.Cli/Program.cs (Program.cs:82) passes the raw argument vector to RunSession, which calls RegisterNames(args) at Program.Diagnostics.cs:142
EXPECTED: "MyNightSky" is written to the session's `.names` list, exactly as the equivalent two-token form `--name MyNightSky` does, so the Redactor replaces it case-insensitively in the bundled log text (research R8: registered names become stable placeholders, even inside words), giving "Access to the path 'C:\pics\<placeholder>.png' is denied."
ACTUAL: the token `--name=MyNightSky` is neither equal to `--name` nor does it end in `.starcross`, so nothing is registered and the bundle still contains the user-typed name `C:\pics\MyNightSky.png`; when the value does end in `.starcross` (e.g. `--name=MyProj.starcross`) the else-if branch instead registers the whole literal token as a name, because `Path.GetFileName("--name=MyProj.starcross")` is `"--name=MyProj.starcross"`, while the real name `MyProj.starcross` is still never registered.
```

## src/Starcross.Cli/StretchOptionSet.cs

Checked: src/Starcross.Cli/StretchOptionSet.cs @ 212fe3005c0b87ba6150279f0ccaec1fb3ad6258
2026-12-20 07:42, qwen3.8:27b, commit cef9b7df, 8.3 min, 0 reported

## src/Starcross.App.Core/Editing/RefinePreviewChain.cs

Checked: src/Starcross.App.Core/Editing/RefinePreviewChain.cs @ 3350f3730b5a07053ed3dfe5fac240562084c623
2026-12-20 07:48, qwen3.8:27b, commit cef9b7df, 5.6 min, 0 reported

## src/Starcross.Mosaic/PanelPairing.cs

Checked: src/Starcross.Mosaic/PanelPairing.cs @ c55941478be29975f98fb09f8a263ee1c7c53636
2026-12-20 07:55, qwen3.8:27b, commit cef9b7df, 7 min, 1 reported

### Q-146

```text
SUMMARY: Two panels whose only common sky is a small, star-sparse corner get linked anyway, so one panel is placed using pairs that are not really shared stars and the mosaic comes out warped or shows a seam.
METHOD: ExplainsTheOverlap
LINE: `        return paired >= LeastShareOfOverlap * Math.Min(mapped.Count, inA);`
INPUT: Two panels whose overlap is a small corner of sky (the corner-overlap views the test suite exercises, e.g. `PanelView(4.6,-3.4,1)` vs `PanelView(-4.6,3.4,-2)` in `PanelPairingTests.ACornerOverlapIsNeverLinkedWrongly`), where a bent perspective fit maps most of B's stars into A's rectangle but only a handful of A stars sit in the corner where 15+ chance near-pairs line up within 1 px.
CALLER: `src/Starcross.Mosaic/MosaicBuilder.cs`, `Links` (calls `PanelPairing.Link` for each candidate panel pair)
EXPECTED: `Link` returns null, because the corner contains too few genuinely shared stars to justify a link.
ACTUAL: `Grow`'s final gate passes: the residual is small (the chance pairs are close), and `ExplainsTheOverlap` returns true because `Math.Min(mapped.Count, inA)` takes the small count of A stars inside the corner (`inA`), so `paired >= 0.35 * inA` is satisfied — `Link` then returns a `PanelLink` whose pairs are not the same stars. (Using `Math.Max` instead would require `paired` to be a good share of the many mapped B stars and reject this case, while still accepting true overlaps where the two counts agree.)
```

## src/Starcross.Cli/Program.Normalize.cs

Checked: src/Starcross.Cli/Program.Normalize.cs @ bacd1c07631d4ac3780adf902e8ab86a3f167d73
2026-12-20 08:00, qwen3.8:27b, commit cef9b7df, 4.7 min, 1 reported

### Q-147

```text
SUMMARY: Pressing Ctrl+C while `starcross normalize run` is processing kills the whole process with no message, while every other processing command (align, stack, debayer, …) stops cleanly and tells you what was kept.
METHOD: NormalizeRun
LINE: var report = LocalNormalizer.Run(
INPUT: a project with several aligned lights; start `starcross normalize run project.starcross` and press Ctrl+C while the lights are still being processed
CALLER: the command action set in BuildNormalizeRunCommand (src/Starcross.Cli/Program.Normalize.cs, lines 41–59), which invokes NormalizeRun
EXPECTED: the same behavior as `starcross align run` and `starcross stack run`: the keypress is intercepted via Console.CancelKeyPress (as RunWithCancellableBackend does, src/Starcross.Cli/Program.Backend.cs:189–195), the run is canceled through its token, an "error: … was canceled; … kept" line is printed (Program.Backend.cs:210–211), and the command exits with its normal exit code with finished lights kept
ACTUAL: NormalizeRun calls LocalNormalizer.Run directly (line 109) with the default, never-canceled token (LocalNormalizer.Run's cancellationToken parameter, src/Starcross.Normalize/LocalNormalizer.cs:48), registers no Console.CancelKeyPress handler, and nothing between it and Main handles one either (Execute/ExecuteInvariant in src/Starcross.Cli/Program.cs and RunSession in src/Starcross.Cli/Program.Diagnostics.cs:140–161 only catch exceptions), so the operating system's default action terminates the process mid-run: no cancellation message, an abnormal exit code, the session marker left behind (so the next run warns "an earlier run of Starcross did not end normally", Program.Diagnostics.cs:109), and the process can die while a normalized image in the project's `normalized` folder is still being written
```

## src/Starcross.Compute/Tiling/RunMemoryBudget.cs

Checked: src/Starcross.Compute/Tiling/RunMemoryBudget.cs @ ce782d51f9f6a012843d0a5bfbe91eaddd73ae16
2026-12-20 08:05, qwen3.8:27b, commit cef9b7df, 5.5 min, 0 reported

## src/Starcross.App.Core/Editing/ToneService.cs

Checked: src/Starcross.App.Core/Editing/ToneService.cs @ 8398c6c20acf4dc36a8a9db24574f9122d233766
2026-12-20 08:13, qwen3.8:27b, commit cef9b7df, 7.3 min, 2 reported

### Q-148

```text
SUMMARY: Keeping a step's picture for the first time fails with an error instead of saving the file.
METHOD: Retain
LINE: `                File.Delete(note);`
INPUT: The first time the user keeps a step's picture, so the note `<path>.from` does not exist yet (e.g. keeping the SCNR picture where neither `scnr.fits` nor `scnr.fits.from` is present).
CALLER: `StepPreviewRouter.RetainAsync` in `src\Starcross.App.Core\Editing\StepPreviewRouter.cs`, which calls `toneService.Retain(wanted, KeptPictures.PathOf(project, step), CancellationToken.None)`.
EXPECTED: The step's picture is rendered, written to `path`, and `path` is returned.
ACTUAL: The early-return guard is skipped (the note is absent), and line 78 calls `File.Delete` on a note that does not exist. `File.Delete` throws a missing-file exception, so no picture is written; `RetainAsync` catches it and turns it into an error message, so the user's first attempt to save a step's picture fails.
```

### Q-149

```text
SUMMARY: After the source frame is replaced by a different one with the same last-write time, keeping the picture again shows the old picture.
METHOD: Retain
LINE: `                var from = $"{_opened!.Value.Written.Ticks}\n{list.Identity}";`
INPUT: The input frame's content is replaced by a different exposure whose last-write-time is unchanged (e.g. a master restored from a versioned backup that preserved the timestamp), then the user keeps the same step's picture again with the same adjustments.
CALLER: `StepPreviewRouter.RetainAsync` in `src\Starcross.App.Core\Editing\StepPreviewRouter.cs`, which calls `toneService.Retain(wanted, KeptPictures.PathOf(project, step), CancellationToken.None)`.
EXPECTED: The picture is re-rendered from the new frame content and written to the path.
ACTUAL: The note records only the input's last-write-time plus the list identity, so it still equals the new input's write-time; the guard at line 71 matches and `Retain` returns the previously written file without re-rendering, so the user sees the old picture rather than the new frame's result.
```

## src/Starcross.Pipeline/Stages/AlignStage.cs

Not checked, to be tried again: 2026-12-20 08:24, qwen3.8:27b, commit cef9b7df, 11.4 min

```text
API Error: 500 no user query found in messages. This is a server-side issue, usually temporary — try again in a moment. If it persists, check your inference gateway (localhost:11434).
```

## src/Starcross.Pipeline/DiskSpaceEstimate.cs

Checked: src/Starcross.Pipeline/DiskSpaceEstimate.cs @ e2f23c27bfffdac15e8b2b03fd93f1292372cc2f
2026-12-20 08:26, qwen3.8:27b, commit cef9b7df, 1.3 min, 1 reported

### Q-150

```text
SUMMARY: A run that is refused for lack of space is told it "needs up to 0 KB" on a drive with "0 KB free", because any byte count under about 52 rounds to zero in the size text
METHOD: Size (shown through the public `Figures` and `Describe`)
LINE:         return string.Create(CultureInfo.InvariantCulture, $"{value:0.#} {unit}");
INPUT: `new DiskSpaceEstimate(50, 0, 10, @"C:\")` — a run whose required size is 50 bytes on a drive with 10 bytes free (50 > 10, so `Fits` is false); `Describe()` is then used as the refusal message
CALLER: src\Starcross.Pipeline\PipelineRunner.cs, `CheckReadinessAndDisk` (line 172), which puts `disk.Describe()` into the refused `RunReport`; the estimate is built by src\Starcross.Pipeline\DiskSpaceEstimator.cs, `Of` (lines 43–44)
EXPECTED: both sizes show as non-zero, e.g. "needs up to 0.1 KB, with 0.01 KB free" (or a byte count), so the message says the run needs some space and the drive has less
ACTUAL: `Describe()` returns "Not enough disk space: this run needs up to 0 KB, with 0 KB free on C:\. Free some room on that drive and run it again." — the `0.#` format rounds 50/1024 = 0.049 and 10/1024 = 0.0098 to 0 and drops the decimal, so the user is told a run needing zero bytes does not fit on a drive with zero bytes free; the same text appears in the plan report via `ReportText.Format` (src\Starcross.Pipeline\ReportText.cs:18)
```

## src/Starcross.Compute/Tiling/PositionedExecutor.cs

Checked: src/Starcross.Compute/Tiling/PositionedExecutor.cs @ 9f3850287a836fc332e9ff95e60a0255fb90cc1f
2026-12-20 08:30, qwen3.8:27b, commit cef9b7df, 4.5 min, 0 reported

## src/Starcross.Cli/Program.Locate.cs

Checked: src/Starcross.Cli/Program.Locate.cs @ 6f6e4e594f4639b5c198a538ac441fad8c0e67a4
2026-12-20 08:42, qwen3.8:27b, commit cef9b7df, 11.7 min, 2 reported

### Q-151

```text
SUMMARY: When the file you asked for with --file is already in the project, the error names a different file's path instead of the one you asked about, so you cannot tell what happened to your file.
METHOD: ApplyLocateRepair
LINE: ? $"{proposal.Taken[0].To} is already another file of the project; nothing was changed."
INPUT: A project whose files include C:\old\aaa\a.fits (missing, not on disk), C:\old\zzz\z.fits (missing, not on disk), D:\new\aaa\a.fits (on disk) and D:\new\zzz\z.fits (on disk); then run: project locate p.starcross D:\new --file C:\old\zzz\z.fits
CALLER: Locate in src/Starcross.Cli/Program.Locate.cs passes the --file value through ApplyLocateRepair into MissingFileRepair.Search (src/Starcross.Core/Projects/MissingFileRepair.cs), whose taken list is built in missing-path order and read back at Taken[0]
EXPECTED: An error that the requested file z.fits was not fixed because its found copy D:\new\zzz\z.fits is already another file of the project
ACTUAL: The error says "D:\new\aaa\a.fits is already another file of the project; nothing was changed.", naming the earlier-sorted file aaa\a.fits's candidate and saying nothing about the requested z.fits
```

### Q-152

```text
SUMMARY: Giving a directory whose name contains an invalid path character crashes the CLI with a crash report instead of the clean "directory is missing or cannot be read" refusal.
METHOD: Locate
LINE: return Refuse($"the directory is missing or cannot be read: {Path.GetFullPath(directory)}");
INPUT: project locate p.starcross "C:\bad*name" (or any directory argument with an invalid character such as * or ?)
CALLER: BuildLocateCommand's SetAction in src/Starcross.Cli/Program.Locate.cs passes the raw directory argument into Locate; the guard at line 34 runs before the try block
EXPECTED: "error: the directory is missing or cannot be read: C:\bad*name" on stderr with exit code 2, like every other bad input of this command
ACTUAL: Directory.Exists("C:\bad*name") is false, then Path.GetFullPath("C:\bad*name") throws ArgumentException (illegal characters in path); nothing in Locate catches it, so the top-level handler in RunSession (src/Starcross.Cli/Program.Diagnostics.cs) writes a crash report, prints "error: Starcross stopped because of an unexpected problem." and exits 1
```

## src/Starcross.Mosaic/SolvedPlacement.cs

Checked: src/Starcross.Mosaic/SolvedPlacement.cs @ 42b6ecab9634f7dc6ca1bea3a8010c3bb74cf983
2026-12-20 08:51, qwen3.8:27b, commit cef9b7df, 9.3 min, 3 reported

### Q-153

```text
SUMMARY: A panel whose header gives its rotation as CROTA2 (or a PCi_j matrix) instead of a CD matrix is read as if it had no rotation at all, so the finished mosaic can carry a sky orientation that is wrong by the amount of the header's rotation, with no warning.
METHOD: TryReadWcs
LINE: var b = Number(entries, "CD1_2") ?? 0;
INPUT: Two overlapping 4096 x 4096 panels with headers of the common capture-software form CTYPE1='RA---TAN', CTYPE2='DEC--TAN', CRVAL1/CRVAL2 = the true centers, CDELT1 = CDELT2 = 0.0032 (deg/pixel) and CROTA2 = 30 on both panels (no CD1_1..CD2_2 cards), whose stars place the panels parallel to each other.
CALLER: src/Starcross.Mosaic/MosaicBuilder.cs, method Survey (line 269, SolvedPlacement.TrySolve per panel; the WCS then drives HeadersAgree at line 209 and Write/ApplyCombinedWcs at line 541); also src/Starcross.Pipeline/Stages/ReferenceSky.cs, method Solve (line 68), which uses the returned WCS for one frame with no cross-check.
EXPECTED: The header's 30-degree rotation is honored in the returned TangentWcs, or the header is refused (null) so the panel falls back to plate solving, which recovers the true rotation.
ACTUAL: b and c are read only from CD1_2/CD2_1 and default to 0, so the WCS has the right center and scale but zero rotation; HeadersAgree passes because the centers agree and the header turn (0) matches the placement turn (0) within the 10-degree tolerance, and the combined image is written with a sky orientation 30 degrees off, which the user sees as a rotated mosaic in any plate-solving or sky-map software.
```

### Q-154

```text
SUMMARY: A header that declares its units in radians (CUNIT = 'rad') is read as if the numbers were degrees, so the frame is given a sky position off by roughly 57 times and a pixel scale off by the same factor, accepted without complaint.
METHOD: TryReadWcs
LINE: if (Text(entries, "CTYPE1")?.StartsWith("RA--", StringComparison.Ordinal) != true
INPUT: One frame with CTYPE1='RA---TAN', CTYPE2='DEC--TAN', CUNIT1='rad', CUNIT2='rad', CRVAL1 = 1.570796 (90 degrees in radians), CRVAL2 = 0.349066 (20 degrees in radians), CDELT1 = CDELT2 = 5.6E-05 (radians/pixel) — a legal FITS header.
CALLER: src/Starcross.Pipeline/Stages/ReferenceSky.cs, method Solve (line 68, SolvedPlacement.TryReadWcs), which returns the result directly as the frame's solution; also src/Starcross.Pipeline/GradientMarkPlacement.cs, method ReadStack (line 85).
EXPECTED: The units declared by CUNIT1/CUNIT2 are honored (values converted to degrees), or a non-degree header is refused so the frame is plate-solved.
ACTUAL: The acceptance gate checks only CTYPE1, CRVAL1, CRVAL2 and the scale numbers, never CUNIT, so CRVAL1 is taken as 1.57 degrees and CDELT as 5.6E-05 deg/pixel: the frame's WCS is about 90 degrees off in position and about 57 times too small in scale, and Solve returns it as the frame's sky coordinates, which the user sees as completely wrong positions for the finished image.
```

### Q-155

```text
SUMMARY: A header that gives only one of the two reference pixels (which FITS defines as defaulting the missing one to 1) is treated as if it had no reference pixel at all, so the frame's center is taken at the CRVAL position instead of the true middle of the image.
METHOD: TryReadWcs
LINE: if (Number(entries, "CRPIX1") is { } px && Number(entries, "CRPIX2") is { } py)
INPUT: A 4096 x 4096 frame with CTYPE1='RA---TAN', CRVAL1 = 180, CRVAL2 = 20, CDELT1 = CDELT2 = 0.0032, CRPIX1 = 3000 and no CRPIX2 card (legal FITS: the missing CRPIX defaults to 1.0), as in a hand-edited header.
CALLER: src/Starcross.Pipeline/Stages/ReferenceSky.cs, method Solve (line 68, SolvedPlacement.TryReadWcs), which adopts the result without comparing it to the stars; in the mosaic path the same input arrives via src/Starcross.Mosaic/MosaicBuilder.cs, method Survey.
EXPECTED: With reference pixel (3000, 1), the tangent point is the sky position of the image center, offset from CRVAL by the CD matrix times ((2047.5 - 2999), (2047.5 - 0)) — here roughly 3 degrees in RA and 6.5 degrees in Dec.
ACTUAL: Because both CRPIX1 and CRPIX2 must be present, the correction on line 47 is skipped entirely and the WCS is built with CRVAL as the center, so the frame's sky coordinates are wrong by about 7 degrees (up to half a frame), and in the single-frame pipeline that is used as the frame's solution with no check against the stars.
```

## src/Starcross.Mosaic/PanelMatching.cs

Checked: src/Starcross.Mosaic/PanelMatching.cs @ 8f9b16415b10c2771cfbd923153d989ac0c8e824
2026-12-20 08:58, qwen3.8:27b, commit cef9b7df, 6.9 min, 0 reported

## src/Starcross.Sharpen/AutoUnsharpMask.cs

Checked: src/Starcross.Sharpen/AutoUnsharpMask.cs @ b1a7801cd53b012526a3f8717c0eabb43b5c4e85
2026-12-20 09:04, qwen3.8:27b, commit cef9b7df, 5.8 min, 2 reported

### Q-156

```text
SUMMARY: Auto Unsharp scores the picture as if masked, no-count pixels were real sky, so it picks the wrong sliders on a picture with masked regions
METHOD: Optimize
LINE:         ImageMeasurements measured = search.Measurements ?? new(channels, null, width, height);
INPUT: a 3-channel picture in 0 to 1 whose chosen Auto area contains a patch of pixels the stack recorded with count 0 (masked out) but which hold a finite value, e.g. 64x64 of 0.0, sitting in the sky
CALLER: src/Starcross.App.Core/Editing/ToneService.cs, the Auto Unsharp path at line 140, which passes picture.Planes with no count plane
EXPECTED: those pixels are excluded from the statistics, the way the same picture is measured when a count plane is present (AutoArea.HasData: "finite and, when there is a count plane, its count is above 0")
ACTUAL: Optimize can only measure with counts: null, so the 0.0 masked patch is counted in the area choice (SquareScorer.Census), the sky level, the noise estimate and the clipping count inside SharpnessObjective, and the chosen amount, radius and threshold are computed from statistics that include pixels with no data
```

### Q-157

```text
SUMMARY: if the search context still holds measurements of an earlier picture, Auto Unsharp scores the new picture against the old one or crashes while cropping it
METHOD: Optimize
LINE:         ImageMeasurements measured = search.Measurements ?? new(channels, null, width, height);
INPUT: the same search context is used for two pictures in succession: Auto Unsharp runs on picture A (800x800), the step's picture is then made again as picture B (640x640), and Auto Unsharp runs on B with that same context, as the parameter allows ("Where the search is remembered")
EXPECTED: a measurement of B is used, because ImageMeasurements says "It belongs to that image: once the image is made again, a new one is needed"
ACTUAL: measured is A's, so area, before and the SharpnessObjective are built from A's pixels while the trials sharpen B's planes; when B is smaller than A's area coordinates, area.Crop(c, width) throws ArgumentOutOfRangeException from Array.Copy, and when the sizes happen to fit, B is silently scored against A's sky, stars and noise
```

## src/Starcross.Core/Catalog/FileCorrectionStore.cs

Checked: src/Starcross.Core/Catalog/FileCorrectionStore.cs @ 5b2b939a2defb89883db6130a31230fb8ad812b5
2026-12-20 09:10, qwen3.8:27b, commit cef9b7df, 6.2 min, 0 reported

## src/Starcross.Cli/Program.Paths.cs

Checked: src/Starcross.Cli/Program.Paths.cs @ f1231b794d04e3d8def31c68f27f7c8a434a3ad9
2026-12-20 09:18, qwen3.8:27b, commit cef9b7df, 8 min, 1 reported

### Q-158

```text
SUMMARY: When the project file's name (or its folder) contains a curly brace, a `--copy-files` save dies with an "unexpected problem" crash report instead of showing the copy plan and copying the files
METHOD: CopyAndStore
LINE: `        Console.WriteLine(string.Create(`
INPUT: a project file named `Documents\Starcross\ni{1}ght.starcross` holding a file outside the user data directory, e.g. `C:\data\night\l1.fits`; then `starcross project new "Documents\Starcross\ni{1}ght.starcross" --folders C:\data\night --copy-files`
CALLER: `New` in src/Starcross.Cli/Program.Project.cs (the `project new` command action), which takes the target file name from the command line and passes it into `StoreProject`
EXPECTED: print the "Copying 1 file (… KB) to …\ni{1}ght files from:" plan, copy `l1.fits` beside the project file, and save the project (exit 0)
ACTUAL: the already-interpolated complete string is passed to `string.Create(IFormatProvider, string)`, which parses its argument as a composite format string; the `{1}` in `plan.Destination` is not a valid format hole, so a `FormatException` is thrown on that line. `CopyAndStore` only catches `ProjectCopyException` and `OperationCanceledException`, and the caller's filters don't cover `FormatException`, so it reaches the top-level handler in `RunSession` (Program.Diagnostics.cs): the command ends with "error: Starcross stopped because of an unexpected problem." and a crash report, and nothing is copied or saved
```

## src/Starcross.Core/Catalog/WindowsVolumeResolver.cs

Checked: src/Starcross.Core/Catalog/WindowsVolumeResolver.cs @ d8c829f061631a8142db3c0a42467e1b75a6aa2a
2026-12-20 09:22, qwen3.8:27b, commit cef9b7df, 3.8 min, 3 reported

### Q-159

```text
SUMMARY: A frame on a connected drive is reported as missing and the app crashes instead of moving on, because a location row whose relative path is rooted makes the resolver throw instead of returning null
METHOD: ResolveFullPath
LINE: `            throw new InvalidOperationException($"Relative path '{relativePath}' escapes volume root '{normalizedPath}'.");`
INPUT: Volume "E:" connected; a FrameLocation row (hand-edited or legacy) with VolumeId = E's volume ID and RelativePath = "D:\frames\img.fits"; the project loads that frame
CALLER: src/Starcross.App.Core/Catalog/CatalogSyncService.cs, ResolveFirstExistingLocationAsync (line 962, same call at src/Starcross.Core/Catalog/FrameMirrorService.cs line 291)
EXPECTED: The interface contract says "or null if offline": return null so the caller skips the location or reports the drive offline
ACTUAL: Path.Combine("E:\", "D:\frames\img.fits") is rooted, the StartsWith check fails, and an InvalidOperationException escapes both callers (which have no try/catch around the call), aborting the load
```

### Q-160

```text
SUMMARY: A drive that is connected and holding the project's files is reported as offline because the ID saved last session no longer matches the ID the resolver generates today
METHOD: GetConnectedVolumes
LINE: `            var volumeId = TryGetVolumeGuid(drive.Name) ?? TryGetVolumeSerialId(drive.Name);`
INPUT: A removable USB volume that has no volume GUID (the fallback exists exactly for this) gets ID "SERIAL-1A2B3C4D" and the frame is cataloged under it; after a repair/format or a clone the volume serial is 5E6F7A8B (or a second drive with the same serial is plugged in); the project is opened again
CALLER: src/Starcross.App.Core/Catalog/CatalogSyncService.cs, IndexSingleFileAsync (line 1156 persists vol.VolumeId), then resolved by CatalogSyncService.ResolveFirstExistingLocationAsync (line 962) / FrameMirrorService.ResolveAvailableExternalSourceAsync (line 291)
EXPECTED: The docstring promises a "persistent OS volume identifier": the saved ID should still find the same volume (or a collision should be detectable), so the file resolves to its live path
ACTUAL: ResolveVolumeById("SERIAL-1A2B3C4D") matches nothing (or matches the other same-serial drive, returning its letter first), ResolveFullPath returns null or a path on the wrong drive, File.Exists fails, and the user gets a "connect drive / file missing" result for a connected drive that contains the file
```

### Q-161

```text
SUMMARY: The same volume mounted under two drive letters resolves a recorded relative path under the wrong letter, so an existing file is reported as missing
METHOD: ResolveVolumeById
LINE: `        return GetConnectedVolumes().FirstOrDefault(v =>`
INPUT: A folder symlinked to a drive letter, `mklink /D E: C:\shots`; a frame cataloged from E:\frame.fits (VolumeId = the volume GUID, RelativePath = "frame.fits", relative to E:\); the frame is requested later
CALLER: src/Starcross.Core/Catalog/FrameMirrorService.cs, ResolveAvailableExternalSourceAsync (line 291 calls ResolveFullPath with that volumeId and relative path)
EXPECTED: The path resolves under the letter the relative path was recorded against: E:\frame.fits (physically C:\shots\frame.fits), which exists
ACTUAL: GetConnectedVolumes lists both C:\ and E:\ with the same volume ID, FirstOrDefault picks C:\ (earliest letter), ResolveFullPath returns C:\frame.fits, File.Exists is false, and the app prompts "drive offline" for a drive that is connected and holds the file
```

## src/Starcross.Mosaic/PanelStarFinder.cs

Checked: src/Starcross.Mosaic/PanelStarFinder.cs @ a004f9a09a3040e4f1438ca8e4f2d31808ef4ec3
2026-12-20 09:31, qwen3.8:27b, commit cef9b7df, 8.7 min, 1 reported

### Q-162

```text
SUMMARY: A mosaic run whose panels are 4-channel images (e.g. RGB + Ha) dies with an unhandled exception instead of refusing with a readable message.
METHOD: Find
LINE: var found = StarDetector.Detect(backend, filled, width, height, options, tileBudgetBytes, cancellationToken);
INPUT: two overlapping panels whose image files each carry four channels (NAXIS=3 with four planes), each with a valid WCS header in its metadata, passed to MosaicBuilder.Run.
CALLER: MosaicBuilder.Survey (src/Starcross.Mosaic/MosaicBuilder.cs, the PanelStarFinder.Find call at MosaicBuilder.cs:272)
EXPECTED: the run returns a MosaicReport with a refusal/failure and a readable message, exactly as it does for every other invalid panel (unreadable file, count map of the wrong size, or a color panel mixed with a mono one: "all panels must be alike").
ACTUAL: StarDetector.Detect rejects anything but one or three channels (StarDetector.cs:35, "A light has one or three channels.") and throws ArgumentException; TrySolve already returned the header WCS, so Find reaches the call above and lets the exception out; MosaicBuilder.Run's catch clauses (GpuException, PanelReadException, StackException, IOException, UnauthorizedAccessException, OutOfMemoryException) do not cover ArgumentException, and its documented exception contract names only OperationCanceledException, so the exception escapes Run unhandled and the run crashes.
```

## src/Starcross.Sharpen/AutoWaveletSharpener.cs

Not checked, to be tried again: 2026-12-20 09:43, qwen3.8:27b, commit cef9b7df, 12.1 min

```text
API Error: Claude's response exceeded the 128000 output token maximum. To configure this behavior, set the CLAUDE_CODE_MAX_OUTPUT_TOKENS environment variable.
```

## src/Starcross.App.Core/Projects/PathQuestions.cs

Not checked, to be tried again: 2026-12-20 09:54, qwen3.8:27b, commit cef9b7df, 11.2 min

```text
API Error: 500 no user query found in messages. This is a server-side issue, usually temporary — try again in a moment. If it persists, check your inference gateway (localhost:11434).
```

## src/Starcross.App.Core/Known/AsteroidsViewModel.cs

Checked: src/Starcross.App.Core/Known/AsteroidsViewModel.cs @ 51d937643c00efd0e7e52c8e43fc10190cdbf614
2026-12-20 09:56, qwen3.8:27b, commit cef9b7df, 2 min, 2 reported

### Q-163

```text
SUMMARY: With no working connection to the asteroid data server, clicking Download crashes the app instead of showing an error message in the dialog
METHOD: DownloadAsync
LINE: public Task DownloadAsync() => GetAsync(_store.DownloadAsync);
INPUT: The user clicks the Download button while the machine has no network connection (or the server is down or the request times out); HttpClient.GetAsync in HttpKnownAsteroidDownloader.DownloadToFileAsync fails and throws HttpRequestException
CALLER: src/Starcross.App/Views/MainWindow.xaml.cs, OnAsteroids (wires vm.DownloadAsync to the dialog's primary button via DialogButtonRow.StayOpen)
EXPECTED: The dialog's error line shows a plain-language message (the store's "The asteroid data could not be downloaded: …") and the stored data stays as it was
ACTUAL: KnownAsteroidStore.DownloadAsync only wraps IOException or UnauthorizedAccessException or OperationCanceledException, so HttpRequestException is not converted to KnownAsteroidDataException, and AsteroidsViewModel.GetAsync catches only OperationCanceledException (when canceled) and KnownAsteroidDataException; the HttpRequestException escapes ImportAsync's await in the dialog's button handler as an unhandled exception and the app crashes
```

### Q-164

```text
SUMMARY: Importing a file that disappears between picking it and reading it crashes the app instead of showing an error message in the dialog
METHOD: ImportAsync
LINE: public Task ImportAsync(string path) => GetAsync(token => _store.ImportAsync(path, token));
INPUT: The user picks astorb.dat.gz from a removable or network drive in the Choose file dialog, and the drive is disconnected (or the file is deleted) before the import's Task.Run opens it, so File.OpenRead in KnownAsteroidStore.ReadSource throws FileNotFoundException
CALLER: src/Starcross.App/Views/MainWindow.xaml.cs, ChooseAsteroidFile (awaits vm.ImportAsync(file.Path))
EXPECTED: The dialog's error line shows the plain-language "The asteroid data could not be read or stored: …" message and the stored data stays as it was
ACTUAL: FileNotFoundException is a FileLoadException, not an IOException or ArgumentException, so it does not match KnownAsteroidStore.Import's IsUnreadable filter and is not wrapped in KnownAsteroidDataException, and AsteroidsViewModel.GetAsync catches only OperationCanceledException (when canceled) and KnownAsteroidDataException; the FileNotFoundException escapes into the dialog's button handler as an unhandled exception and the app crashes
```

## src/Starcross.Cli/Program.SettingsSupport.cs

Checked: src/Starcross.Cli/Program.SettingsSupport.cs @ 348573ccb1b1c4b7d94ac23fe9f0ca22ae89f1ce
2026-12-20 10:04, qwen3.8:27b, commit cef9b7df, 7.9 min, 2 reported

### Q-165

```text
SUMMARY: Typing both `--rejection` and `--no-rejection` turns the setting off no matter which flag you typed last, instead of refusing the contradictory pair like the project refuses `--normalize` with `--no-normalize`.
METHOD: GivenSettings
LINE:         options.Where(o => IsGiven(result, o.Option)).GroupBy(o => o.Key).ToDictionary(g => g.Key, g => g.Last().Value() ?? string.Empty);
INPUT: `starcross gradient run myproject.starcross --no-rejection --rejection` (the user types the positive `--rejection` last, intending rejection on)
CALLER: the `SetAction` lambda in `BuildGradientRunCommand` (src/Starcross.Cli/Program.Gradient.cs:54-56), which lists `(rejection, "gradient.rejection", ...)` then `(noRejection, "gradient.rejection", ...)`
EXPECTED: the two options that set one setting are refused with exit code 2, as the project's own option-pair rule does for `--normalize`/`--no-normalize` (tests/Starcross.Cli.Tests/RunOptionPairCliTests.cs), so the user can fix the conflict
ACTUAL: `g.Last()` keeps the `--no-rejection` entry because it is listed later in the array, so `gradient.rejection` resolves to "false" (off) and the run proceeds with rejection off, regardless of the order the flags were typed
```

### Q-166

```text
SUMMARY: Typing both the visible `--denoise-color` flag and the hidden legacy `--denoise-colour` flag silently uses the hidden flag's value, so the value typed for the visible flag is ignored.
METHOD: GivenSettings
LINE:         options.Where(o => IsGiven(result, o.Option)).GroupBy(o => o.Key).ToDictionary(g => g.Key, g => g.Last().Value() ?? string.Empty);
INPUT: `starcross run myproject.starcross --denoise-colour 0.2 --denoise-color 0.8` (the user types the current, documented flag last, intending color strength 0.8; the same pair occurs in `denoise run`)
CALLER: the `SetAction` lambda in `BuildRunCommand` (src/Starcross.Cli/Program.Run.cs:187-188), which lists `(denoiseColor, "denoise.color", ...)` then `(legacyDenoiseColor, "denoise.color", ...)` for the hidden option declared at Program.Run.cs:79
EXPECTED: the value typed for the current visible `--denoise-color` option applies (or the pair is refused with exit code 2 per the project's option-pair rule), since `--denoise-colour` is hidden and exists only to keep old scripts working
ACTUAL: `g.Last()` keeps the legacy entry because it is listed later in the array, so `denoise.color` resolves to 0.2 and the run uses the hidden legacy value; typing the flags in the opposite order gives the same 0.2
```

## src/Starcross.App.Core/Steps/AsteroidReviewRows.cs

Checked: src/Starcross.App.Core/Steps/AsteroidReviewRows.cs @ 095ba2e95c2e0a8e4eb56435563bd54ff2aac097
2026-12-20 10:09, qwen3.8:27b, commit cef9b7df, 4.7 min, 0 reported

## src/Starcross.App.Core/Catalog/CatalogFrameRowViewModel.cs

Checked: src/Starcross.App.Core/Catalog/CatalogFrameRowViewModel.cs @ a8ee5e49d13358ca2725780b8b0ad46ca98f5eef
2026-12-20 10:11, qwen3.8:27b, commit cef9b7df, 2.3 min, 3 reported

### Q-167

```text
SUMMARY: For a frame whose byte size is large enough that rounding to three significant figures reaches 1024, the file-size cell shows only the unit with an empty number.
METHOD: ByteSizeText
LINE: public string ByteSizeText => DiskUsageFormatter.Format(Row.ByteSize, _culture);
INPUT: A row with ByteSize = 1152921504606846976 (2^60 bytes = 1024 PB). DiskUsageFormatter.Format divides 1024 down to the value 1024 at the last unit (PB); FormatThreeSigFigs rounds it to 1024, sees it is >= 1024, and returns (string.Empty, promoted) expecting a carry into the next unit, but unitIndex is already the last unit, so no carry happens.
CALLER: src/Starcross.App.Core/Catalog/DatabaseViewerViewModel.cs, LoadNextPageAsync (and ReloadFromStartAsync), which passes each catalog row straight into the view model.
EXPECTED: The cell shows a number in a valid unit (e.g. "1024 PB" or "1.00 EB").
ACTUAL: The cell shows " PB" — a space and the unit, no number, because the rounded value was dropped and there is no unit left to carry into.
```

### Q-168

```text
SUMMARY: If a frame records a binning value for only one axis, the binning cell is blank even though the known value is available.
METHOD: BinningText
LINE: public string BinningText => Row.BinningX is int bx && Row.BinningY is int by
INPUT: A row with BinningX = 2 and BinningY = null (one axis present, the other not, as the nullable record fields allow).
CALLER: src/Starcross.App.Core/Catalog/DatabaseViewerViewModel.cs, LoadNextPageAsync, which wraps every catalog row in this view model.
EXPECTED: The cell shows the binning value that is known (e.g. "2" or "2×–"), the way every other nullable cell in this row shows its own value independently.
ACTUAL: Because both values must be present, the fallback is string.Empty, so the present value 2 is hidden and the cell is blank.
```

### Q-169

```text
SUMMARY: A row whose numbers follow the user's region can show Yes/No and location words in a different language, mixing two languages in the same row.
METHOD: PlateSolvedText
LINE: public string PlateSolvedText => Labels.Text(Row.IsPlateSolved ? "DatabaseViewer_Yes" : "DatabaseViewer_No");
INPUT: A row built with culture new CultureInfo("de-DE") (or the machine with format locale de-DE) while the process UI language is en-US — Labels.Text looks the string up with CultureInfo.CurrentUICulture (Labels.cs, line 17), not with the row's culture, while every number cell in the same row uses the de-DE culture.
CALLER: src/Starcross.App.Core/Catalog/DatabaseViewerViewModel.cs, LoadNextPageAsync, which passes the row with no culture, so numbers use the user's region (SG-7.12) but the label uses the machine's UI language.
EXPECTED: The label is resolved in the same language/region the row's numbers are written in, so the row is consistent.
ACTUAL: ExposureText shows "0,5" (German region) while PlateSolvedText shows "Yes" and LocationText shows "Local only" (English UI language) in the same row.
```

## src/Starcross.App.Core/Catalog/OpticsQuestionViewModel.cs

Checked: src/Starcross.App.Core/Catalog/OpticsQuestionViewModel.cs @ 24fba99a629484ca0da64210bb48c6e1ba6521b6
2026-12-20 10:17, qwen3.8:27b, commit cef9b7df, 5.4 min, 1 reported

### Q-170

```text
SUMMARY: After the user picks the dialog's own suggested folder, the name box shows the word "Unknown", the Save button stays disabled, and nothing tells the user why, so the answer they gave is not recorded.
METHOD: SelectedIndex
LINE: Camera = _choices[value].Camera;
INPUT: A source folder `E:\Incoming\Mystery` holds one light frame that records no camera (telescope "Scope" is recorded), so the gap asks only for the camera. The user data directory contains a managed folder `Optics_Scope_MyCam` whose hand-edited `optics.json` says `{"camera":"Unknown","telescope":"Scope"}` (the app itself also produces such names: `SanitizeSegment` falls back to "Unknown", and `SqliteFrameCatalog.cs:445` notes earlier versions stored "Unknown" for un-named cameras). The user opens the question, picks that folder, and presses Save.
CALLER: `AskForMissingOpticsAsync` in `src/Starcross.App.Core/Catalog/CatalogSyncService.cs` (line 218), which builds the view model with `new OpticsQuestionViewModel(gap, gap.Choices(userData, known))`; `OpticsGap.Choices`/`Choice` only test `{ Length: > 0 }` / `is not null`, so the "Unknown" folder is offered as a choice.
EXPECTED: By the file's own rule — "Unknown" reads as no name (`IsName`, line 106) — a folder that records the missing camera as "Unknown" does not name what the gap asks for, so it should not be offered as an answer, or picking it should leave the camera box empty for the user to type a real name, and the user should be able to save.
ACTUAL: The setter copies the choice's "Unknown" straight into `Camera` (line 65), `IsName` then rejects it, `CanSave` stays false, so `Buttons` keeps the Save button disabled (line 36) with no message explaining why; the user must discover on their own that they must overwrite the "Unknown" text or nothing is saved for that folder.
```

## src/Starcross.Quality/Models.cs

Checked: src/Starcross.Quality/Models.cs @ 81adb631125004df5570a8f8f5383def94ba0ed4
2026-12-20 10:19, qwen3.8:27b, commit cef9b7df, 2 min, 1 reported

### Q-171

```text
SUMMARY: When one light is rejected by its score and another light fails to load, the program says "every light was left out" and tells the user to lower --minimum-score or mark lights keep, none of which can bring back the light that failed to load.
METHOD: AllRejected
LINE: public bool AllRejected => Rejected > 0 && Accepted == 0;
INPUT: A project with two lights: `a.fit`, a valid image that scores below the minimum (rejected by the cutoff), and `b.fit`, a corrupted file that fails to read (Outcome Failed, Verdict null) — run `starcross quality run project.starcross`.
CALLER: src/Starcross.Cli/Program.Quality.cs, `QualityRun` (which receives the report from `QualityAssessor.Run` in src/Starcross.Quality/QualityAssessor.cs and checks `report.AllRejected` at Program.Quality.cs:207)
EXPECTED: Since one light failed to load rather than being left out, the run should be reported as having a failed light (the failed file and its message already printed), not as "every light was left out," and the suggested remedies should address the failed file, because no score change can affect it.
ACTUAL: The report has Accepted=0, Rejected=1, Failed=1, so `AllRejected` is true and the CLI prints `error: every light was left out. Lower --minimum-score (now ...), or mark lights keep with starcross quality mark. A light with too few usable stars cannot be kept.` — a false statement about `b.fit` (it was FAILED, not left out, as shown in the line above) and remedies that cannot fix it, since its verdict never came from the score.
```

## src/Starcross.App.Core/Runs/CountedServices.cs

Checked: src/Starcross.App.Core/Runs/CountedServices.cs @ b5c402019fc456fea8a8f66f09eebd3298bc0aa1
2026-12-20 10:25, qwen3.8:27b, commit cef9b7df, 6.2 min, 1 reported

### Q-172

```text
SUMMARY: When the stretch step first loads the stacked image through its Channels query, the status area shows the program as idle, so a click on the status dot flips the graphics card/CPU choice in the middle of the processing.
METHOD: Channels
LINE: public Task<int?> Channels(CancellationToken cancellationToken) => inner.Channels(cancellationToken);
INPUT: A project with a stacked image, stretch method set to Arcsinh or Midtones (not GHS), and the stretch step opened: the histogram plot attaches and fires `_ = _vm.RefreshBaseline()` (GhsPlotCanvas constructor). RefreshBaseline first awaits `Baseline` — the real StretchService returns null for a non-GHS method without reading the image — and then awaits `Channels`, and the real StretchService.Channels (StretchService.cs:54) calls Load and reads and measures the whole stacked image.
CALLER: StretchStepViewModel.RefreshBaseline (src/Starcross.App.Core/Editing/StretchStepViewModel.cs:569), using the stretch service that ShellViewModel.Counted (src/Starcross.App.Core/ShellViewModel.cs:400) wrapped with CountedServices.Wrap.
EXPECTED: As with the other measurement calls on that same image — Baseline, Readout and Preview, all routed through activity.During — the call is counted as working for as long as it lasts (class summary: "their calls counted"; GpuActivity: "Working is any such call, on the card or on the CPU, for as long as it lasts"), so ShellStatusViewModel.IsProcessing is true and the status dot refuses to switch the processor while it runs.
ACTUAL: The call never touches the GpuActivity, so IsWorking stays false and no WorkingChanged event fires while the multi-second image load runs. The dot shows the Ready state with a switch action in the tooltip, and clicking it (MainWindow.OnStatusIndicator → ProcessorViewModel.Activate, whose only guard is status.IsProcessing) performs the GPU/CPU switch while the stretch service is mid-call, contrary to specs/024's "While something is processing, the indicator does not switch."
```

## src/Starcross.App.Core/Storage/ManageStorageViewModelFactory.cs

Checked: src/Starcross.App.Core/Storage/ManageStorageViewModelFactory.cs @ c07b8a5719bd49428bc05d53fb8bbce8139ef5d1
2026-12-20 10:34, qwen3.8:27b, commit cef9b7df, 8.4 min, 1 reported

### Q-173

```text
SUMMARY: When a caller supplies a project-name resolver, a row from the default interim folder is reported as purged and zeroed while its files are never deleted
METHOD: Prepare
LINE: `: [.. rows.Select(r => new StorageStorageProjectItem(...))` — copied exactly from line 50 of `src/Starcross.App.Core/Storage/ManageStorageViewModelFactory.cs`:
`: [.. rows.Select(r => new StorageProjectItem(r.ProjectId, projectName(r.ProjectId), r.InterimReadyBytes, r.InterimOutOfDateBytes))];`
INPUT: Windows machine; the user's chosen interim folder is `D:\Work` (so `WorkingFolder.Root` = `D:\Work` and `WorkingFolder.BuiltInRoot` = `C:\Users\wayne\AppData\Local\Temp\Starcross`); project `P` holds interim files in `C:\Users\wayne\AppData\Local\Temp\Starcross\<P>` (made before the interim folder was changed); the host opens the dialog via `CreateAsync(purger: null, projectName: id => "MyProject")`; the user selects `P`'s row (marked "In the default folder") and clicks Purge.
CALLER: none in the repository reaches this combination — the production caller is `ManageStorage` in `src/Starcross.App/Views/MainWindow.xaml.cs` (line 376), which calls `CreateAsync()` with neither argument; the defect needs a caller that passes a `projectName` resolver while using the default folders, which the public `CreateAsync(IStoragePurger?, Func<Guid, string>?)` accepts (the same call shape appears in `CreateAsync_ListsEveryProjectThatHoldsFiles_UnderTheResolvedName` in `tests/Starcross.App.Core.Tests/Storage/ManageStorageViewModelFactoryTests.cs`, but with a custom purger, which hides it).
EXPECTED: The remapped row keeps the measured row's `IsDefaultFolder = true` (as the non-remapped path sets it in `ManageStorageRows.Row`), so `Purge` routes it to the built-in folder's purger, which deletes `C:\Users\wayne\AppData\Local\Temp\Starcross\<P>` and only then the row is zeroed — the behavior proven by `TheDefaultFolderIsListedToo_AndPurgedOnlyWhenChosen` in `tests/Starcross.App.Core.Tests/Storage/ManageStorageFolderTests.cs`.
ACTUAL: The remapped row is built with the bare constructor, so `IsDefaultFolder` falls back to `false` (and `CanSelect` to `true`, discarding any refusal). `Purge` (line 81) therefore sends it to the `D:\Work` purger; `AppDataPurger.PurgeProjects` finds `D:\Work\<P>` does not exist, silently `continue`s, and returns an empty success result, so the view model reports "purged" and zeros the row while the files in the default folder remain on disk (and a row that was refused elsewhere becomes selectable because its `CanSelect = false` is dropped).
```

## src/Starcross.Stretch/BandStreamer.cs

Checked: src/Starcross.Stretch/BandStreamer.cs @ 0b5d4300af15f0d0ed9e161b2246411025a103ab
2026-12-20 10:40, qwen3.8:27b, commit cef9b7df, 6.5 min, 0 reported

## src/Starcross.Mosaic/HomographyFit.cs

Checked: src/Starcross.Mosaic/HomographyFit.cs @ bc2662d236d59da5648cec82ad10fd095c7826d3
2026-12-20 10:43, qwen3.8:27b, commit cef9b7df, 3 min, 0 reported

## src/Starcross.Pipeline/Stages/SharpenStage.cs

Checked: src/Starcross.Pipeline/Stages/SharpenStage.cs @ 76edd072d15f4192e0dcc2796b4746dc97870fda
2026-12-20 10:50, qwen3.8:27b, commit cef9b7df, 6.7 min, 2 reported

### Q-174

```text
SUMMARY: After a sharpen run that skipped for lack of stars, a later run reports the stage as reused with "the saved sharpened image is current", although no sharpened image exists and the skip reason disappears from the report
METHOD: Check
LINE: `action == LightAction.Reuse ? "the saved sharpened image is current" : "the sharpened image is out of date or missing",`
INPUT: A project whose linear image has fewer than 10 usable stars (e.g. a very blurry frame), with sharpen.deconvolution = 0.5 and sharpen.amount = 0. Run the pipeline once (the sharpen stage measures, finds too few stars, skips, saves a Skipped record and deletes any earlier image). Then run the pipeline again with nothing changed.
CALLER: src/Starcross.Pipeline/RunPlanner.cs, PlanActiveStage (stores the check's Reuse light and reason in the plan), carried into the report by src/Starcross.Pipeline/PipelineRunner.cs, TryRecordNonRunningStage
EXPECTED: The second run reports the cached skip the way the first run did: a skip whose reason is "Fewer than 10 usable stars were found to measure blur." (this is exactly what Sharpener returns when its Run is called with the same files, via SharpenOutcomes.Reused, which re-maps a saved Skipped record to a Skipped report)
ACTUAL: Sharpener.Plan/IsCurrent treat a Skipped record as current, so Check answers Reuse and the report says the sharpen stage was reused with 1 light handled and the reason "the saved sharpened image is current" — yet sharpen/sharpen.fits does not exist (the skip deleted it), the skip reason is no longer shown, and the rest of the pipeline still uses the unsharpened linear image because StageInputs.UsesSharpen/HasCurrentResult reject the Skipped record. The same state is reported as "reused, 1, saved image is current" on the second run and as "reused, 0, fewer than 10 usable stars..." on the first.
```

### Q-175

```text
SUMMARY: On a computer whose locale uses a comma as the decimal separator, the sharpen report line shows the FWHM with a comma while every other stage's report line always uses a dot
METHOD: Describe
LINE: `return $"FWHM {b.Fwhm:F2} px ({b.StarCount} stars)";`
INPUT: Any successful deconvolution run (deconvolution > 0, at least 10 usable stars, e.g. a measured FWHM of 2.345 px from 12 stars) on a machine with a comma-decimal OS locale such as de-DE
CALLER: src/Starcross.Pipeline/Stages/SharpenStage.cs, Run (the Sharpened and Reused arms), itself invoked by src/Starcross.Pipeline/PipelineRunner.cs, RunRemainingStages
EXPECTED: The number formatted with the invariant culture, "FWHM 2.35 px (12 stars)", as in every sibling stage's report line: ColorStage, DenoiseStage, GradientStage, QualityStage and StretchStage all call ToString with CultureInfo.InvariantCulture in their Describe methods, and SharpenCards writes SHFWHM invariant too
ACTUAL: The string interpolation formats b.Fwhm with the current culture, so the stage line reads "FWHM 2,35 px (12 stars)" on that machine, mixing decimal separators with the dot-decimal lines of the other stages in the same report.
```

## src/Starcross.Color/Models.cs

Checked: src/Starcross.Color/Models.cs @ 0010877c5514d1b4ae9be4a4ae8131083bc6d971
2026-12-20 10:53, qwen3.8:27b, commit cef9b7df, 2.9 min, 0 reported

## src/Starcross.App.Core/Projects/IProjectService.cs

Checked: src/Starcross.App.Core/Projects/IProjectService.cs @ 27ceb3f7d2c5dfbd87ec8c941a099a1c2ff4a988
2026-12-20 10:55, qwen3.8:27b, commit cef9b7df, 2 min, 1 reported

### Q-176

```text
SUMMARY: A mosaic setting the user changes is silently not saved and the panel snaps back to the old value, because `SetMosaic` has an empty default implementation that a caller going through `IProjectService` can hit with no error.
METHOD: SetMosaic
LINE:     void SetMosaic(ProjectViewModel project, MosaicSettings mosaic) { }
INPUT: A project whose saved `Mosaic.MatchSky` is true; the user toggles "Match sky" off in the Project view, and the change is dispatched to `SetMosaic` through `IProjectService` on an implementation that does not declare the member (the interface's empty default now legally satisfies the contract).
CALLER: `MosaicViewModel.UpdateMosaic` (src/Starcross.App.Core/Projects/MosaicViewModel.cs:155), via the `setMosaic` action wired in the `ShellViewModel` constructor (src/Starcross.App.Core/ShellViewModel.cs:160) to `environment.Projects.SetMosaic(view, mosaic)` with `Projects` typed `IProjectService` (src/Starcross.App.Core/ShellEnvironment.cs:24).
EXPECTED: The new `MosaicSettings` is written to the project file and applied to the open project, like the sibling abstract members `SetMosaicPattern`/`SetMosaicOverrides` (both saved through `ProjectService.ChangeMosaic`, ProjectService.cs:184-195).
ACTUAL: The call returns immediately from the empty default body: nothing is written, `project.Mosaic` still holds the old value, so the panel's getters — which read `workspace.Project.Mosaic` (MosaicViewModel.cs:70, 82, 97, 110) — revert to the previous setting, and reopening the project file confirms the user's change was lost.
```

## src/Starcross.App.Core/Catalog/DatabaseColumnViewModel.cs

Checked: src/Starcross.App.Core/Catalog/DatabaseColumnViewModel.cs @ 58bc63f226b655602be48cff00496959e760a94c
2026-12-20 10:58, qwen3.8:27b, commit cef9b7df, 3.3 min, 1 reported

### Q-177

```text
SUMMARY: In a non-English UI language, a filtered column's header is announced by the screen reader with the English word "filtered" mixed into the otherwise translated text.
METHOD: HeaderAutomationName
LINE:             var filterPart = _isFiltered ? ", filtered" : string.Empty;
INPUT: The UI language is set to a non-English language so the localized Strings resources resolve to it; the user opens the stand-alone Database viewer and applies a filter to a column (e.g. Date Obs), so that column's IsFiltered becomes true; the header's accessible name is read (visually bound via AutomationProperties.Name or read aloud).
CALLER: src/Starcross.App.Core/Catalog/DatabaseViewerViewModel.cs, ApplyColumnFilterAsync -> SyncColumnHeaders (sets col.IsFiltered = true)
EXPECTED: The filter-state phrase should be supplied by the localized Labels resources, exactly as the title and the "sorted ascending/descending" phrase already are (via SortHeader.AccessibleName -> Labels.Text), so the whole accessible name is in the UI language — matching the project rule in Labels.cs that accessible names come from Labels and a view/VM holds no literal.
ACTUAL: The method appends the hardcoded English literal ", filtered" (line 78) to the localized title and sort text, so the announced name mixes the UI language with English, e.g. "… <translated title>, <translated sort phrase>, filtered".
```

## src/Starcross.Mosaic/Models.cs

Checked: src/Starcross.Mosaic/Models.cs @ a65cfd44e7d3a8d6755240e6f811b45ac621f4a8
2026-12-20 11:01, qwen3.8:27b, commit cef9b7df, 2.4 min, 1 reported

### Q-178

```text
SUMMARY: After importing the star catalog, the next mosaic run says the image was reused and hands back the old combined image without sky coordinates instead of recombining it.
METHOD: Fingerprint
LINE: `    $"mosaic-1;{Method};{MatchBrightness};{MatchSky};{FeatherWidth};{Reference?.ToUpperInvariant()}");`
INPUT: A two-folder mosaic project whose panel headers carry no sky coordinates, first run with no star catalog imported (so `{dataRoot}/catalogs/stars.sccat` does not exist); the run succeeds via star links and writes the combined image without sky coordinates plus its `mosaic.json` record. Then the user imports the star catalog file and runs the same project again with the same panel files and settings.
CALLER: `MosaicPanelRunner.TryRun` (src/Starcross.Pipeline/MosaicPanelRunner.cs:73-79) builds the options via `CombineOptions` (line 305, `Catalog = catalog`, sourced from `CatalogSource.For` at PipelineRunner.cs:217-224) and passes them to `MosaicBuilder.Run`.
EXPECTED: The catalog changes what can be solved (SolvedPlacement.cs:68-83), so the settings fingerprint should differ and the run should recombine, producing the combined image with sky coordinates (MosaicBuilder.cs:209, 224, 539-541) — i.e. `MosaicResult.Combined`.
ACTUAL: `Catalog` is not part of the fingerprint and is not fingerprinted anywhere in the manifest, so `MosaicManifest.Matches` (MosaicManifest.cs:71) sees identical settings and unchanged panel files, `MosaicBuilder.Reusable` (MosaicBuilder.cs:88-95) returns the saved record, and the run reports `MosaicResult.Reused` with the earlier image that lacks the sky coordinates the catalog would have provided.
```

## src/Starcross.Pipeline/Stages/DenoiseStage.cs

Checked: src/Starcross.Pipeline/Stages/DenoiseStage.cs @ 1e734bbacee43af9834b8a94462a37bc18112a46
2026-12-20 11:08, qwen3.8:27b, commit cef9b7df, 7.2 min, 2 reported

### Q-179

```text
SUMMARY: After hand-editing the saved denoise record, a run that should simply reuse the saved denoised image instead fails the whole run with an internal null-reference error.
METHOD: Run
LINE: return "noise " + string.Join(", ", report.Noise.Select(n => $"{n.Channel.ToLowerInvariant()} {Num(n.Before)} to {Num(n.After)}"));
INPUT: A project that already has a current saved result (denoise/denoise.fits and denoise.json, with the record matching the unchanged input image and settings); the user then hand-edits denoise.json, deleting the "Channel" property from one entry of Record.Noise (or setting the entry to null); then starts a pipeline run with noise reduction enabled.
CALLER: src/Starcross.Pipeline/PipelineRunner.cs, RunRemainingStages (which calls the stage via RunStageWithMemoryRetry)
EXPECTED: The stage reuses the saved denoised image and reports its saved before/after noise figures; if the record were unusable it would be rebuilt, since DenoiseManifest.Load is designed to turn a damaged record into "no record" and never throw.
ACTUAL: Denoiser.Run reuses the record (its currency check never reads the Noise list) and returns it; Describe then throws a NullReferenceException at n.Channel.ToLowerInvariant(). Run only catches DenoiseException, so the exception escapes the stage and the whole run is recorded as failed with the raw "Object reference not set to an instance of an object." text, even though the denoised image on disk is intact and valid.
```

### Q-180

```text
SUMMARY: When the denoise result folder exists but cannot be read, the pre-run check throws an exception instead of reporting the stage's state, so the run cannot even be planned.
METHOD: Check
LINE: StageCheck.AnyFile(paths.DenoiseFolder));
INPUT: A project whose earlier denoise run created the denoise folder; then the account loses read access to that folder (e.g. a permissions change or a sync glitch); then the user starts a pipeline run with noise reduction enabled.
CALLER: src/Starcross.Pipeline/RunPlanner.cs, BuildPlan (which calls stage.Check with no try/catch around it)
EXPECTED: The check treats the unreadable saved result as missing or out of date (or reports a readable problem) and the plan is still produced.
ACTUAL: StageCheck.AnyFile's Directory.EnumerateFiles throws UnauthorizedAccessException/IOException, which propagates out of Check and BuildPlan, aborting planning with an unhandled exception rather than a stage result.
```

## src/Starcross.Sharpen/Models.cs

Checked: src/Starcross.Sharpen/Models.cs @ d068dae45810e6441dbe0609f3ca93da6ce9ebe0
2026-12-20 11:10, qwen3.8:27b, commit cef9b7df, 1.8 min, 0 reported

## src/Starcross.Pipeline/Stages/ColorStage.cs

Checked: src/Starcross.Pipeline/Stages/ColorStage.cs @ c03c38fe7f6125d35c7012c80d3201e15bed0e87
2026-12-20 11:17, qwen3.8:27b, commit cef9b7df, 6.9 min, 1 reported

### Q-181

```text
SUMMARY: when the color step is run while the stacked image it calibrates is absent, the user sees the whole run fail ("The color stage failed: There is no stacked image to calibrate. Run stacking first.") and lose the remaining stages, instead of the step being reported as skipped like the monochrome "nothing to calibrate" case
METHOD: Run
LINE: `                _ => Failed(report.Message ?? "color calibration failed") with { GpuError = report.GpuError },`
INPUT: a project working folder that holds no `stack/stack.fits` or count file for the project — the exact state this stage's own `Check` plans to run for, returning `Needed` with `LightAction.Run` and the reason "no stacked image is available yet" (ColorStage.cs lines 27–29)
CALLER: MosaicPanelRunner.RunPostStackStages (src/Starcross.Pipeline/MosaicPanelRunner.cs, line 241), which calls `stage.Run` for every stage whose `Check` reports needed; PipelineRunner.RunRemainingStages (src/Starcross.Pipeline/PipelineRunner.cs, line 476) makes the same call for planned stages
EXPECTED: `ColorResult.NothingToCalibrate` — documented "There is no stacked image to work on; nothing was written" — to be treated like the other no-op outcome in this same switch, `SkippedMono` (line 62), i.e. `StageState.Skipped`, leaving the run open to continue
ACTUAL: the switch (lines 56–65) has no arm for `NothingToCalibrate`, so it falls into the failure arm at line 64 and reports `StageState.Failed`; `PipelineRunner.RunRemainingStages` then sets the run to `RunState.Failed` (PipelineRunner.cs lines 494–497) and stops, so sharpen, wavelet, denoise and stretch never run
```

## src/Starcross.Pipeline/Stages/WaveletStage.cs

Checked: src/Starcross.Pipeline/Stages/WaveletStage.cs @ 740c47fe311f65e0563c1ae8bd202b293ad5579e
2026-12-20 11:23, qwen3.8:27b, commit cef9b7df, 6.6 min, 2 reported

### Q-182

```text
SUMMARY: After one run that had nothing to sharpen, every later plan tells the user "the saved wavelet-sharpened image is current" even though no wavelet image was ever saved
METHOD: Check
LINE: action == LightAction.Reuse ? "the saved wavelet-sharpened image is current" : "the wavelet-sharpened image is out of date or missing",
INPUT: a project whose linear image is already stretched (its header carries a STRETCHD card); wavelet sharpening switched on with a non-zero strength; run the pipeline once so the wavelet stage skips and stores a "Skipped" record in wavelet.json with wavelet/wavelet.fits deleted, then plan or run again with the same files and settings
CALLER: RunPlanner.PlanActiveStage in src/Starcross.Pipeline/RunPlanner.cs, which calls stage.Check and uses the returned Reason as the stage plan's reason
EXPECTED: the plan says the wavelet stage has no saved image (or repeats the skip reason, "Input image is already stretched; wavelet sharpening was skipped"), and downstream stages read the linear image
ACTUAL: WaveletSharpener.Plan counts a saved "Skipped" record as current, so Check returns LightAction.Reuse and the plan/report claims "the saved wavelet-sharpened image is current" although wavelet/wavelet.fits does not exist
```

### Q-183

```text
SUMMARY: The run report says the wavelet stage "reused" a saved result when it actually did nothing and there is no saved result to have reused
METHOD: Run
LINE: new StageRunResult(new StageOutcome(Name, StageState.Reused, 0, 0, clock.Elapsed, report.Message ?? "wavelet sharpening skipped", memory), [], warnings),
INPUT: a project whose linear image is already stretched (STRETCHD header card); wavelet sharpening on with a non-zero strength; the pipeline runs the wavelet stage, which hits the "Input image is already stretched" path and returns SharpenResult.Skipped
CALLER: RunStageWithMemoryRetry in src/Starcross.Pipeline/PipelineRunner.cs, which calls stage.Run with the stage's options and progress
EXPECTED: the stage outcome is StageState.Skipped (as ColorStage maps its own skipped result) so the report line and the summary count it as skipped
ACTUAL: the outcome is StageState.Reused, so the report prints "wavelet: reused, 0 lights, 0 refused" and counts it in "reused" in the summary, contradicting its own message "Input image is already stretched; wavelet sharpening was skipped"
```

## src/Starcross.Sharpen/Manifest/SharpenManifest.cs

Checked: src/Starcross.Sharpen/Manifest/SharpenManifest.cs @ 351cee23d27ab7fa141599c463c9191a2241b20e
2026-12-20 11:26, qwen3.8:27b, commit cef9b7df, 2.3 min, 1 reported

### Q-184

```text
SUMMARY: Reusing a saved sharpen result crashes the step instead of succeeding when the saved record has no warnings list (a hand-edited or older-build manifest), because the record deserializes with a null value in a field the rest of the code treats as non-null.
METHOD: Load
LINE: 59: return JsonSerializer.Deserialize<SharpenManifestFile>(json, JsonOptions) ?? new SharpenManifestFile();
INPUT: A project's sharpen.json whose Record block has no "Warnings" property (removed by hand-edit, or written before the app started saving warnings), with Image/Count stamps and OptionsFingerprint still matching the current inputs; then the user re-runs the sharpening step, which plans to reuse the saved result.
CALLER: Sharpener.cs — SettledWithoutReading (Sharpener.cs:492) calls SharpenManifest.Load(paths.ManifestFile) and passes the record to SharpenOutcomes.Reused (SharpenOutcomes.cs:32); the null list reaches SharpenStage.cs:65 (warnings.AddRange(report.Warnings)) and Program.Sharpen.cs:105/136 (report.Warnings.Count / foreach over report.Warnings).
EXPECTED: The record loads with an empty warnings list, so the saved result is reported as Reused with no warnings.
ACTUAL: System.Text.Json passes null for the missing Warnings parameter, so record.Warnings is null despite the non-nullable IReadOnlyList<string> declaration (SharpenManifest.cs:27); SharpenOutcomes.Reused copies it into SharpenReport.Warnings unchecked, and the reuse then throws ArgumentNullException in the pipeline (SharpenStage.cs:65) or NullReferenceException in the CLI, so the step fails with a crash instead of reusing the saved result.
```

## src/Starcross.Debayer/Models.cs

Checked: src/Starcross.Debayer/Models.cs @ 520dff0b82526fcc5b857b2ab7af3e80ce846b40
2026-12-20 11:29, qwen3.8:27b, commit cef9b7df, 3.2 min, 0 reported

## src/Starcross.Mosaic/FolderFrameReader.cs

Checked: src/Starcross.Mosaic/FolderFrameReader.cs @ 581ce5e65f26fb688691f43b96ecbf0fafb0c665
2026-12-20 11:34, qwen3.8:27b, commit cef9b7df, 4.5 min, 1 reported

### Q-185

```text
SUMMARY: A light whose header gives its rotation with the classic CDELT + CROTA2 cards is treated as unrotated, so its panel ends up with the wrong sky orientation — folders that belong to the same panel are split into separate panels (or mismatches are accepted), and the panel's RA/Dec center is wrong.
METHOD: ReadImage
LINE: var wcs = SolvedPlacement.TrySolve(backend, planes, frame.Width, frame.Height, frame.Metadata, catalog, tileBudgetBytes, cancellationToken);
INPUT: a lights folder whose representative frame (e.g. `orion001.fit`) has a standard FITS header CTYPE1='RA---TAN', CTYPE2='DEC--TAN', CRVAL1=180.0, CRVAL2=45.0, CDELT1=0.01, CDELT2=0.01, CROTA2=90.0 and no CD1_1/CD1_2/CD2_1/CD2_2 cards (the form guiding/capture software and the FITS standard still use), plus a second folder in the project that truly overlaps it; both are passed through ReadImage by PanelPlanner.Plan.
CALLER: src/Starcross.Pipeline/PanelPlanner.cs, method Plan (src/Starcross.Pipeline/PanelPlanner.cs:133)
EXPECTED: per the FITS standard and the repo's own contract (specs/054-photometric-color/contracts/cli-and-api.md:45, which lists `CDELT1/2 + CROTA2` as a valid header the WCS read must accept), the WCS should carry the rotation: CD = CROTA2·diag(CDELT1,CDELT2), i.e. for CROTA2=90 the matrix (0, 0.01, −0.01, 0), so the panel's footprint and center sit at 90° to the sky axes as the header says.
ACTUAL: SolvedPlacement.TryReadWcs (src/Starcross.Mosaic/SolvedPlacement.cs:21-31) builds the matrix as `CD1_1 ?? CDELT1`, `CD2_2 ?? CDELT2` with the off-diagonals hardcoded to 0 and never reads CROTA2 (no code in src does — the only CROTA reference is the key-filter regex in src/Starcross.Solve/WcsHeader.cs:14), so ReadImage returns a TangentWcs with no rotation at all; PanelGrouper's overlap decision (spec 040 R10's 75% test) and the group center at src/Starcross.Pipeline/PanelPlanner.cs:178 are then computed with the panel rotated incorrectly.
```

## src/Starcross.Stretch/StretchReportText.cs

Checked: src/Starcross.Stretch/StretchReportText.cs @ 140e065e2fabe3972981d681f7b33a86c39f2075
2026-12-20 11:42, qwen3.8:27b, commit cef9b7df, 8.9 min, 0 reported

## src/Starcross.Mosaic/MosaicManifest.cs

Checked: src/Starcross.Mosaic/MosaicManifest.cs @ 2eaf906f811a8afb6883ffdeb50ffd84c062b607
2026-12-20 11:47, qwen3.8:27b, commit cef9b7df, 4.6 min, 2 reported

### Q-186

```text
SUMMARY: Hand-editing a value in the saved mosaic record so a number field holds a non-number makes the next mosaic run throw an unhandled exception instead of rebuilding
METHOD: Load
LINE: `catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)`
INPUT: A combined image exists and the `mosaic.json` beside it is hand-edited so a numeric field holds a non-numeric string, e.g. `"countTime": "yesterday"` (or `"imageLength": "10 MB"`); then the mosaic is run or planned again
CALLER: MosaicBuilder.Reusable (src\Starcross.Mosaic\MosaicBuilder.cs), which calls `MosaicManifest.Load(ManifestFile(paths))` from `Plan` and `Run`
EXPECTED: Per the method's own summary, Load returns null for a file that cannot be read, the saved record is treated as missing, and the mosaic is rebuilt
ACTUAL: The serializer options use `JsonSerializerDefaults.Web` (line 46), whose `AllowReadingFromString` makes System.Text.Json parse the string into the `long` property and throw `System.FormatException` ("The value could not be parsed as a 64-bit integer"); that type is not in the catch filter, so it escapes Load — and since `Reusable` is called before Run's try block and `Plan` has no catch at all, the caller gets an unhandled exception instead of a rebuild
```

### Q-187

```text
SUMMARY: Choosing a different star catalog and re-running reuses the previously combined mosaic even for panels whose position came from plate-solving with the old catalog
METHOD: Matches
LINE: `if (Settings != options.Fingerprint || Inputs.Count != panels.Count)`
INPUT: A panel whose header has no sky coordinates; first run with `MosaicOptions.Catalog` set to catalog A (the mosaic is combined and its record saved); second run with the same, unchanged panel files but `Catalog` set to a different plate-solving catalog B
CALLER: MosaicPanelRunner (src\Starcross.Pipeline\MosaicPanelRunner.cs:77), which builds the options with `Catalog = catalog` (line 305) and calls `MosaicBuilder.Run`, which reaches `Matches` through `Reusable`
EXPECTED: The second run recomputes the mosaic, solving the unsolved panel's placement with the new catalog, because `MosaicOptions.Fingerprint` documents itself as "naming every setting that changes the numbers" and `Catalog`'s own summary says it is used to plate-solve panels that lack sky coordinates
ACTUAL: `Fingerprint` (src\Starcross.Mosaic\Models.cs:57) is built only from Method, MatchBrightness, MatchSky, FeatherWidth and Reference, so the stored `Settings` string is identical for both runs, the panel fingerprints still match, `Matches` returns true, and the run returns `Reused` with the placement solved from catalog A
```

## src/Starcross.App.Core/Projects/MastersUsed.cs

Checked: src/Starcross.App.Core/Projects/MastersUsed.cs @ 2d0f6d22aaa3f460c871006e3b031c6a77177b21
2026-12-20 11:52, qwen3.8:27b, commit cef9b7df, 4.7 min, 2 reported

### Q-188

```text
SUMMARY: For a project whose calibration record was written before it stored each light's folder, the "Masters used" entry ends in a dangling "in" with no folder name, e.g. "used by 2 lights in "
METHOD: For
LINE:                 .Select(m => (Master: m, Folder: Path.GetDirectoryName(l.SourcePath) ?? string.Empty)))
INPUT: A project whose calibration.json light entries have no source path (records written before specs/034, which the code still loads and reuses; such entries fall back to the light's bare file name) where a dark or flat master was applied to those lights
CALLER: FileListsViewModel.cs, RefreshMastersAsync, which calls MastersUsed.For(project) when the Calibrate step is shown
EXPECTED: The entry names what used the master, or omits the "in ..." phrase when the record holds no folder for the light
ACTUAL: The light's source is the bare file name, so Path.GetDirectoryName returns an empty string and the entry's detail reads "…; used by 2 lights in " with nothing after "in"
```

### Q-189

```text
SUMMARY: A calibration record that names the same master bias twice makes the "Masters used" list throw instead of displaying
METHOD: For
LINE:         var biases = CalibrationRecord.BuiltBiases(paths).ToDictionary(b => b.Master.Path, StringComparer.OrdinalIgnoreCase);
INPUT: A hand-edited calibration.json holding two bias master entries with the same output file (for example "master-bias.fits" and "MASTER-BIAS.FITS")
CALLER: FileListsViewModel.cs, RefreshMastersAsync, which calls MastersUsed.For(project)
EXPECTED: The list shows the masters, one entry per master, as it does for a record with unique paths
ACTUAL: ToDictionary throws ArgumentException ("An item with the same key has already been added"), which escapes For and the list cannot be built
```

## src/Starcross.Cosmetic/Models.cs

Checked: src/Starcross.Cosmetic/Models.cs @ e11b0fdb1530e0fb470517c72a51d22bfad26a5c
2026-12-20 11:52, qwen3.8:27b, commit cef9b7df, 0.4 min, 0 reported

## src/Starcross.Stretch/Models.cs

Checked: src/Starcross.Stretch/Models.cs @ 0a0682b6d8dcc05e02f3745293a1f25ffd5b7f18
2026-12-20 11:56, qwen3.8:27b, commit cef9b7df, 3.4 min, 0 reported

## src/Starcross.Sharpen/Manifest/WaveletManifest.cs

Checked: src/Starcross.Sharpen/Manifest/WaveletManifest.cs @ 18f3e278600f94c530d258437c72fa68e1d83326
2026-12-20 11:59, qwen3.8:27b, commit cef9b7df, 3.3 min, 2 reported

### Q-190

```text
SUMMARY: If the saved manifest already exists and is marked read-only, re-running the wavelet stage on an already-stretched input crashes instead of reporting that it was skipped, and the previously saved sharpened image has already been deleted.
METHOD: Save
LINE: AtomicFile.Write(path, stream =>
INPUT: A previous run wrote the manifest and sharpened image; the manifest file is then set read-only (e.g. the user locked it, or it sits on a read-only volume); the stage is then run again with an input image that LinearImage.IsStretched flags as already stretched.
CALLER: Run in src/Starcross.Sharpen/WaveletSharpener.Run.cs (stretched-input branch at lines 88-94 calls the private Save at line 211, which calls WaveletManifest.Save); Run in src/Starcross.Pipeline/Stages/WaveletStage.cs wraps that call but catches only SharpenException (line 81).
EXPECTED: The stage ends in a Skipped outcome with "Input image is already stretched; wavelet sharpening was skipped."
ACTUAL: DeleteImage runs first and removes the saved sharpened image; then AtomicFile.Write calls File.Replace, which Windows refuses against a read-only destination (ERROR_ACCESS_DENIED), so an UnauthorizedAccessException propagates out of the stage uncaught (it is not a SharpenException), and the old manifest still points at the now-deleted image.
```

### Q-191

```text
SUMMARY: The saved manifest file starts with a UTF-8 BOM, so any external tool that parses the manifest as strict JSON rejects the file, even though the app itself reads it back fine.
METHOD: Save
LINE: using StreamWriter writer = new(stream, leaveOpen: true);
INPUT: Any run that saves the manifest, followed by the user validating or reading the manifest with a strict JSON parser (for example Python's json.loads on the file text, or jq).
CALLER: Run in src/Starcross.Sharpen/WaveletSharpener.Run.cs (private Save at line 211 calls WaveletManifest.Save).
EXPECTED: The manifest is plain JSON (RFC 8259 allows no BOM) that any JSON parser accepts.
ACTUAL: The default StreamWriter uses UTF-8 with a BOM and writes the EF BB BF preamble into the file, so strict parsers fail on the first bytes; the app's own Load is unaffected only because File.ReadAllText strips the BOM before deserialization.
```

## src/Starcross.App.Core/Steps/AsteroidSkyRefresher.cs

Checked: src/Starcross.App.Core/Steps/AsteroidSkyRefresher.cs @ 87d28a38bfd25a25bbfc19665e755f1d41012ea4
2026-12-20 12:04, qwen3.8:27b, commit cef9b7df, 4.4 min, 2 reported

### Q-192

```text
SUMMARY: After the user imports the star catalog, if the reference frame still cannot be solved, the screen keeps telling them "no star catalog has been imported — import one" instead of showing the real reason for the failure.
METHOD: RefreshAsync
LINE: if (workspace.View == view && updated is { HasWcs: true })
INPUT: A project whose stored asteroid manifest is pixel-only (HasWcs = false, NoSolutionReason = "No star catalog has been imported, so the reference frame could not be plate solved (starcross solve catalog import).") and whose reference frame has a plate-solve hint but does not match the catalog; the user then imports a star catalog into the data root and re-enters the Asteroid step, which starts the refresh.
CALLER: StepDataCoordinator.RefreshStepDataAsync (StepId.Asteroid case, src/Starcross.App.Core/Steps/StepDataCoordinator.cs), which loads the old manifest into the view model and then starts `_refreshAsteroidSky` without awaiting it.
EXPECTED: The candidates section shows the new reason there is no RA or Dec (FR-025: detection "MUST still report pixel results and say why... in the candidates section of the app"), matching the reason the stage saved to the manifest, e.g. "The reference frame could not be plate solved. ...".
ACTUAL: The stage saves the manifest with the new reason (AsteroidPipelineStage.TrySolveAndIdentifyAsync saves it precisely because the reason changed), but RefreshAsync only calls asteroid.LoadManifest when `updated.HasWcs` is true, so the view model keeps the old manifest and the user keeps seeing the stale instruction to import a catalog they have already imported.
```

### Q-193

```text
SUMMARY: When the sky refresh succeeds, the candidate the user had selected is deselected and the picture jumps back to the reference frame.
METHOD: RefreshAsync
LINE: asteroid.LoadManifest(updated, manifestPath);
INPUT: A pixel-only manifest is shown and the user has selected candidate AST-01 (picture showing AST-01's aligned frame); a star catalog is imported and the user re-enters the Asteroid step; the reference frame solves successfully, so the refresh completes and reloads the manifest into the same view model.
CALLER: StepDataCoordinator.RefreshStepDataAsync (StepId.Asteroid case), which loads the manifest into the view model (preserving the user's selection) and then starts the refresh that finishes while that selection is still held.
EXPECTED: The view model's own rule for re-reading the same results ("The same results read again keep their selection") applies: the same frames and pixel detections are re-read, so the selection and the frame being shown are kept while the RA/Dec columns get filled in.
ACTUAL: LoadManifest keeps only candidates whose held detections are SequenceEqual to the new ones, but the refresh's WCS projection sets RaDegrees/DecDegrees on every FrameDetection record (null before), so the equality check fails for every candidate, the kept list is empty, _selected is cleared, the table shows no selection and the picture reverts to the reference frame.
```

## src/Starcross.App.Core/Settings/UserDataQuestionViewModel.cs

Checked: src/Starcross.App.Core/Settings/UserDataQuestionViewModel.cs @ b05c85ffb8c854a053277c5588ac1dc4aeb00978
2026-12-20 12:05, qwen3.8:27b, commit cef9b7df, 1.7 min, 1 reported

### Q-194

```text
SUMMARY: Type a folder with an illegal character in it and press "Use", and the app crashes instead of the dialog staying open with the reason.
METHOD: TryAccept
LINE: `        catch (UserDataException ex)`
INPUT: In the question dialog, set the folder text to `C:\Data:backup` (a colon in the middle of the name) and click the primary button.
CALLER: `AskUserDataDirectory` in `src/Starcross.App\Views\MainWindow.xaml.cs` (its `PrimaryButtonClick` handler, `args.Cancel = !question.TryAccept()`, passes that text in through `Path`).
EXPECTED: Per `TryAccept`'s own contract ("False, with Problem saying why, when it cannot be taken; nothing is then stored or created"), it should return false and show the reason in `Problem`, with the dialog still open.
ACTUAL: `Choose` calls `Destination(path)`, which calls `Path.GetFullPath(path)` (`src/Starcross.Core\UserDataDirectory.cs:292`) outside `Choose`'s try/catch; `GetFullPath` throws `ArgumentException` ("Illegal characters in path") for that input (a `PathTooLongException` does the same for an over-260-character path). Neither type is a `UserDataException`, so the `catch (UserDataException ex)` at line 54 lets it escape `TryAccept` and the unhandled exception crashes the app instead of explaining the problem in the dialog.
```

## src/Starcross.App.Core/Projects/MosaicRepairViewModel.cs

Checked: src/Starcross.App.Core/Projects/MosaicRepairViewModel.cs @ 1e58d9785aa709ba61c70834c5292613cbf1c700
2026-12-20 12:13, qwen3.8:27b, commit cef9b7df, 7.9 min, 0 reported

## src/Starcross.Core/Projects/Decisions/CorrectionValues.cs

Checked: src/Starcross.Core/Projects/Decisions/CorrectionValues.cs @ 5e620bc10c80467cebd5570b3ddce936662e1367
2026-12-20 12:18, qwen3.8:27b, commit cef9b7df, 4.2 min, 1 reported

### Q-195

```text
SUMMARY: A binning entered the way the app itself displays it (2×2), or typed with spaces (2 x 2), is rejected as an invalid correction value.
METHOD: Parse
LINE: var parts = text.ToLowerInvariant().Split('x');
INPUT: The user opens the binning correction and enters "2×2" — the exact binning the Database viewer table shows (RegionalNumberTests.cs asserts `BinningText` equals "2×2" with the U+00D7 sign); typing "2 x 2" is rejected the same way.
CALLER: src/Starcross.App.Core/Projects/ProjectCommands.cs, method Correction — `Enter = text => CorrectionValues.Parse(field, text, CultureInfo.CurrentCulture)` with `field` = CorrectionField.Binning (line 284)
EXPECTED: The value is parsed and saved as "2x2", the form the CLI help documents ("For example 2x2") and which the same call accepts when typed "2x2".
ACTUAL: `Split('x')` finds no ASCII 'x' in "2×2" (the sign is U+00D7) so `parts.Length` is 1, and "2 x 2" splits into "2 " and " 2", which `int.TryParse` with `NumberStyles.None` rejects (no leading/trailing white allowed); `Parse` therefore returns null, so the correction is not applied.
```

## src/Starcross.Cli/CliServices.cs

Checked: src/Starcross.Cli/CliServices.cs @ fd3516e11fbb4f83ecd07c879b4505d9adc34abe
2026-12-20 12:23, qwen3.8:27b, commit cef9b7df, 5.2 min, 0 reported

## src/Starcross.Compute/ISamplePackBackend.cs

Checked: src/Starcross.Compute/ISamplePackBackend.cs @ 04ed73ed530ffeb675d4f3dbee429e9886500b4d
2026-12-20 12:29, qwen3.8:27b, commit cef9b7df, 6 min, 0 reported

## src/Starcross.Pipeline/UnsavedCorrectionRestore.cs

Checked: src/Starcross.Pipeline/UnsavedCorrectionRestore.cs @ 0cd6edfd1ee7d2db2f35d6742d92fd695456439a
2026-12-20 12:36, qwen3.8:27b, commit cef9b7df, 7.5 min, 1 reported

### Q-196

```text
SUMMARY: After a full run that saved no corrected file, if the debayered file is missing too, `starcross debayer run` silently debayers the uncorrected calibrated light instead of rebuilding the correction first, so the new debayered image keeps the hot and cold pixels and nothing is said about it.
METHOD: IsNeeded
LINE:         return inputs.Where((input, i) => input.Correction is not null && !Starcross.Core.Catalog.SourceCopies.Exists(input.SourcePath) && plans[i].Action == LightAction.Run).Any();
INPUT: A Bayer project with calibration frames and cosmetic correction enabled. A pipeline run completes (it saves the calibrated and debayered files but no corrected file, per specs/045 FR-007/T053). The debayered file is then deleted (or a streaming run that stops after cosmetic leaves none). The user runs `starcross debayer run` on the project.
CALLER: DebayerRun in src/Starcross.Cli/Program.Debayer.cs, which calls RestoreCorrected in src/Starcross.Cli/Program.Backend.cs with stage "debayer".
EXPECTED: The corrected light is made again and saved (as the "quality"/"align" branch and specs/045 T054 require: "never debayers the uncorrected calibrated files"), and debayering then reads the corrected file.
ACTUAL: With no corrected and no debayered file, StageInputs.ResolveDebayerInput falls back to the uncorrected calibrated light with Correction = null (tests/Starcross.Pipeline.Tests/UnsavedCorrectionRestoreTests.cs shows the other cases all pin down), so the `input.Correction is not null` filter on line 47 excludes every light, IsNeeded returns false, no corrected file is made, and Debayerer.Run debayers the uncorrected calibrated light and reports it as "processed" with no warning that the correction was skipped.

I verified the surrounding behavior to rule out alternatives: the quality/align branch (`StageInputs.HasCorrectedWithoutFile`) returns true in this exact state, so only the debayer path has the hole; the naming lists (`CosmeticNames`/`DebayerNames` vs `Debayerer.Plan`'s default list) produce identical output names because corrected names are always disambiguated, so the plan's `Run`/`Reuse` verdicts match the real stage; and the four existing tests in `tests/Starcross.Pipeline.Tests/UnsavedCorrectionRestoreTests.cs` all cover states where a debayered file exists, which is why none of them exercises this case.
```

## src/Starcross.Compute/IStarDetectionCache.cs

Checked: src/Starcross.Compute/IStarDetectionCache.cs @ 3367e9ca2f09d381c13a53aebdc69812f4027daa
2026-12-20 12:41, qwen3.8:27b, commit cef9b7df, 4.6 min, 2 reported

### Q-197

```text
SUMMARY: A perfectly valid frame file that sits in a deep folder structure (full path longer than the system maximum) crashes the quality stage with a PathTooLongException, while the same frame measures fine when no cache is used.
METHOD: Set
LINE: `_entries[Path.GetFullPath(framePath)] = detections;`
INPUT: A project light whose full path exceeds the system-defined maximum length (260 characters on Windows), e.g. `C:\Observations\2026\12\20\M31\sequence_0004\preprocessed\debayered_calibrated\long_project_frame_00000123.fits`; the file exists and the app reads its pixels without issue. The pipeline always passes a non-null `StarDetectionCache` to quality.
CALLER: `src\Starcross.Quality\LightMeasurement.cs`, `TryFromCard` (and `FromFile` via `FrameMeasurer.Measure`, `src\Starcross.Quality\FrameMeasurer.cs:115`) pass `input.Path` into `Set`; the align side hits the same code in `TryTake` from `src\Starcross.Align\KnownStars.cs`, `For`.
EXPECTED: The cache keys the entry (or skips it) and the light is measured and aligned exactly as it would be with a null cache — every call site treats the cache as an optional optimization (`starCache?.Set`, `if (starCache is not null)`).
ACTUAL: `Path.GetFullPath` throws `PathTooLongException` for paths over the system maximum even though the .NET file APIs open that same long path fine (extended-length prefix), so `Set` throws where the identical measurement with `StarCache = null` succeeds. The exception is not among the caught types at the call sites (only `GpuException`/`ImageFileException`/`IOException`), so it aborts the light's measurement — or the whole quality stage — over an optimization-only cache lookup.
```

### Q-198

```text
SUMMARY: Two different frame files whose names differ only in letter case share one cache entry, so one frame can be aligned using the other frame's star detections.
METHOD: Set
LINE: `private readonly ConcurrentDictionary<string, CachedStarDetections> _entries = new(StringComparer.OrdinalIgnoreCase);`
INPUT: A project containing two distinct lights, `C:\data\IMG_0001.FIT` and `C:\data\img_0001.fit`, on a case-sensitive volume (case-sensitive NTFS or ReFS on Windows, or Linux); the two files show different parts of the sky.
CALLER: `src\Starcross.Quality\QualityAssessor.cs`, `Run` (via `LightMeasurement`) calls `Set` for each light in turn; `src\Starcross.Align\KnownStars.cs`, `For` later calls `TryTake` per light.
EXPECTED: Two separate entries — the file system treats the two names as different files, so each light keeps the stars detected from its own pixels.
ACTUAL: The comparer makes both paths the same key, so the second `Set` overwrites the first; the align stage then `TryTake`s `img_0001.fit` and can receive the star peaks detected in `IMG_0001.FIT`. `KnownStars.For` re-measures those foreign peaks on this light's pixels and hands them to the matcher, so the light is rejected as having too few matching stars (or fitted against the wrong star field) even though its own stars would have aligned fine.
```

## src/Starcross.Asteroid/Known/CountingStream.cs

Checked: src/Starcross.Asteroid/Known/CountingStream.cs @ 0bddf54a5d8f86c50c091b763625bca178571614
2026-12-20 12:44, qwen3.8:27b, commit cef9b7df, 3.3 min, 0 reported

## src/Starcross.Core/PooledBuffer.cs

Checked: src/Starcross.Core/PooledBuffer.cs @ a0a6a80cf55ed0408383a3fd446169957aff3fbb
2026-12-20 12:47, qwen3.8:27b, commit cef9b7df, 3.1 min, 1 reported

### Q-199

```text
SUMMARY: Because the buffer is a struct, every copy of it still "owns" the same rented array, so disposing a second copy either crashes the pipeline's write with an InvalidOperationException ("The array was already returned to the pool") or lets two stages silently overwrite each other's image bytes in the pool's array.
METHOD: Dispose
LINE: ArrayPool<T>.Shared.Return(arr);
INPUT: `var a = new PooledBuffer<byte>(4096); var b = a; a.Dispose(); b.Dispose();` — the second `Dispose` is the breaking step.
CALLER: The struct is returned by value, so caller and producer each hold a separate copy of the same struct over one array: `ChannelPlanes.ToBigEndianPooled` (src/Starcross.Normalize/ChannelPlanes.cs:37) and `LightAligner.PackBigEndianPooled` (src/Starcross.Align/LightAligner.cs:279) return their local copy to `PipelineSink.KeepLight` (src/Starcross.Normalize/NormalizedSinks.cs:73, disposed at line 94) and `QueuedFileStore.Store` (src/Starcross.Align/QueuedFileStore.cs:10, disposed at line 25), where the closure capture creates yet another copy; disposing the received copy and its sibling is the concrete input.
EXPECTED: The rented array should be handed back to `ArrayPool<T>.Shared` exactly once across all copies of the struct — once any copy has been disposed, disposing another copy should be a no-op, the way line 34's `Interlocked.Exchange` already makes a second `Dispose` on the same instance safe.
ACTUAL: Each struct copy has its own `_array` field, so line 34 only nulls the field of the copy being disposed; a second copy still sees a non-null `_array` and line 37 returns the very same array to the shared pool again, which refuses the duplicate return and throws `InvalidOperationException` ("The array was already returned to the pool") — or, if the pool has already re-rented that array to another buffer in between, both buffers read and write the same memory, corrupting the packed FITS data being written.
```

## src/Starcross.Core/Catalog/FrameFingerprint.cs

Checked: src/Starcross.Core/Catalog/FrameFingerprint.cs @ da61d752e57f80cc32f61581e3f1539cb47e28c7
2026-12-20 12:54, qwen3.8:27b, commit cef9b7df, 6 min, 2 reported

### Q-200

```text
SUMMARY: A frame taken just before local solar noon is filed in the next day's night folder instead of the current night's folder
METHOD: ComputeOvernightDate
LINE: `var nightStart = observationUtc.UtcDateTime.AddHours(solarOffsetHours - 12.0);`
INPUT: observationUtc = 2024-11-23T18:30:00Z with siteLongitudeDegrees = -97.7431 (this instant is local solar 11:59:02 on Nov 23, 58 seconds before local solar noon)
CALLER: tests/Starcross.Core.Tests/Catalog/SqliteFrameCatalogTests.cs, `Bva_FrameFingerprint_ComputeOvernightDate_HandlesFractionalAnd360EastLongitudes` (the only caller of this method; it passes this exact longitude)
EXPECTED: "2024_11_22" — the instant falls in the night window that began at local solar noon on Nov 22, per the method's own summary and the test's convention
ACTUAL: "2024_11_23" — `DateTime.AddHours(double)` truncates the -18.516206… hour shift to whole minutes ((int)(value * 60.0) = -1110 min), so the night start lands exactly on Nov 23 00:00:00, one day later than the exact arithmetic (Nov 22 23:59:01.7)
```

### Q-201

```text
SUMMARY: A site longitude that is not-a-number blows up the night computation with a cryptic overflow error instead of returning a night name
METHOD: ComputeOvernightDate
LINE: `? ((((lon + 180.0) % 360.0) + 360.0) % 360.0) - 180.0`
INPUT: siteLongitudeDegrees = double.NaN with any observation time, e.g. 2024-11-23T06:30:00Z
CALLER: tests/Starcross.Core.Tests/Catalog/SqliteFrameCatalogTests.cs, `Bva_FrameFingerprint_ComputeOvernightDate_HandlesFractionalAnd360EastLongitudes` (the only caller of this method; it exercises the longitude parameter)
EXPECTED: the non-finite value is handled like the null fallback (longitude 0), giving "2024_11_22" for that time, or a clear `ArgumentException` naming the longitude
ACTUAL: the NaN survives the "normalization" (NaN % 360 is NaN), reaches `AddHours(NaN)`, and the `(int)(NaN * 60.0)` conversion inside `DateTime.AddHours` throws an `OverflowException` that never mentions the input
```

## src/Starcross.Tone/Adjustments/CurveAdjustment.cs

Checked: src/Starcross.Tone/Adjustments/CurveAdjustment.cs @ a2ecbdbf2bec64c24a25aa0459b40644bb138f8a
2026-12-20 13:00, qwen3.8:27b, commit cef9b7df, 5.9 min, 2 reported

### Q-202

```text
SUMMARY: Two curves on the same channel but with different control points are treated as equal when compared through the type's inherited object equality, while their hash codes differ
METHOD: Equals
LINE: public bool Equals(CurveAdjustment? other) =>
INPUT: `new CurveAdjustment(ChannelSelector.All, [new CurvePoint(0, 0), new CurvePoint(1, 1)])` versus `new CurveAdjustment(ChannelSelector.All, [new CurvePoint(0, 0.2f), new CurvePoint(1, 1)])`
CALLER: tests/Starcross.Tone.Tests/FrobozzBvaTests.cs, `AdjustmentListWithNegativeZeroMatchesPositiveZeroInEqualityAndIdentity` (line 13) — `Assert.Equal(posZero.Steps, negZero.Steps)` compares `Adjustment` steps through `EqualityComparer<Adjustment>.Default`, i.e. the virtual `Equals(object)`; the same generic path applied to a `CurveAdjustment` step reaches the base type's equality
EXPECTED: a curve is equal only to one with the same channels and the same points, and equal objects share a hash code
ACTUAL: `Equals(CurveAdjustment?)` is only an overload, not an override; the base record `Adjustment` (src/Starcross.Tone/Adjustments/LevelsAdjustment.cs:8) provides the virtual `Equals(object)` that compares only `Channels`, so both curves compare equal through object equality and generic comparers even though their points differ, while `CurveAdjustment.GetHashCode()` (which hashes the points) gives them different hash codes — "equal" objects with different hashes, and the points ignored
```

### Q-203

```text
SUMMARY: A curve entered with a -0 control point compares equal to the same curve entered with 0, but the two have different hash codes, so deduplication or lookup keyed by the step can treat identical curves as different
METHOD: GetHashCode
LINE: public override int GetHashCode()
INPUT: `new CurveAdjustment(ChannelSelector.All, [new(-0.0f, -0.0f), new(1f, 1f)])` versus `new CurveAdjustment(ChannelSelector.All, [new(0.0f, 0.0f), new(1f, 1f)])`; the `-0.0f` values come from `float.TryParse("-0", ...)` in the CLI curve parsing (src/Starcross.Cli/Program.Adjust.cs, `ParseStep`) and pass `CurveMath.Validate`, since `-0f < 0f` is false
CALLER: tests/Starcross.Tone.Tests/FrobozzBvaTests.cs, `CurveAdjustmentWithNegativeZeroMatchesPositiveZeroInIdentity` (lines 22–23), which builds exactly these two steps and only passes because `AdjustmentList.Identity` rewrites `-0` to `0` in its canonical text
EXPECTED: `a.Equals(b)` being true implies `a.GetHashCode() == b.GetHashCode()`
ACTUAL: the `Equals` overload compares points with `CurvePoint`'s record equality (`-0.0f == 0.0f` is true, so the curves are equal), but `HashCode.Add(float)` hashes by bit pattern, so the `CurvePoint` values — and therefore the `CurveAdjustment` hash — differ for equal values
```

## src/Starcross.Core/DiskSpaceProbe.cs

Checked: src/Starcross.Core/DiskSpaceProbe.cs @ f6048069c0812379946e3ce6aade9b9c4065999c
2026-12-20 13:04, qwen3.8:27b, commit cef9b7df, 4 min, 1 reported

### Q-204

```text
SUMMARY: The program refuses a run for "not enough free space" because it measures a mapped network drive as if it were a local disk, even though it documents that a network share cannot be measured.
METHOD: Measure
LINE: `            if (Path.GetPathRoot(Path.GetFullPath(path)) is not { Length: > 0 } root || root.StartsWith(@"\\", StringComparison.Ordinal))`
INPUT: `Measure` is called with the path `Z:\starcross`, where `Z:` is a network share the user mapped to a drive letter (the same share that, addressed as `\\photos\starcross`, is refused by the check on the previous line); the share has less than 512 MB plus the required bytes free.
CALLER: `src/Starcross.Core/Catalog/FrameMirrorService.cs`, `EnsureSufficientDiskSpace(long requiredBytes)` — line 358, `_diskSpaceProbe.Measure(_userDataDirectory)`, where `_userDataDirectory` is the user's chosen data directory (a mapped network drive is a legal, fully-qualified value).
EXPECTED: Per the class's own summary ("A path on a network share … cannot be measured"), `Measure` returns `null` for network storage, so the free-space check is skipped and the run is allowed to proceed — exactly the result for the identical share addressed as `\\photos\starcross`.
ACTUAL: The `\\` check only recognises UNC roots, so a drive-letter share slips through to `DriveInfo("Z:\")`, which is ready; `Measure` returns `DriveSpace("Z:\", <share free bytes>)`, and the caller throws `InsufficientDiskSpaceException`, refusing the run. The identical share named as a UNC path returns `null` and is allowed — so whether the run is refused depends only on how the user happens to have addressed the share.

Note: I did not report the relative-path behavior (`GetFullPath` resolving against the working directory) or the `NotSupportedException` the sibling probe also catches — neither is reachable through the three real callers, which all pass fully-qualified paths (`PreferenceEditor.cs:133` enforces `Path.IsPathFullyQualified` for the interim folder), consistent with how the project parked its own analogous finding.
```

## src/Starcross.Solve/PlateSolver.cs

Checked: src/Starcross.Solve/PlateSolver.cs @ 12274bbbaadf6b6386952ace88debf529dee0b35
2026-12-20 13:08, qwen3.8:27b, commit cef9b7df, 4.5 min, 2 reported

### Q-205

```text
SUMMARY: Solving a one-shot-color mosaic whose width or height is odd returns a WCS centered 1 full-resolution pixel off in that axis, so the saved WCS disagrees with the solution's own matched stars
METHOD: Solve (the ImageFrame overload: Solve(IComputeBackend, ImageFrame, SolveHint, StarCatalog, SolveOptions?, long, CancellationToken))
LINE: var shiftX = full.CenterX - ((2 * small.CenterX) + 0.5);
INPUT: A single-channel mosaic frame (ChannelCount 1, Metadata.MosaicPattern set) with an odd side, e.g. 5x5 (any Width = 2w+1) or 4095x3071, holding 8+ stars that match the catalog; the solve succeeds
CALLER: SkyFrameSolver.SolveAsync in src/Starcross.App.Core/Display/SkyFrameSolver.cs (also ExecutePlateSolve in src/Starcross.Cli/Program.Solve.cs), which passes the loaded ImageFrame
EXPECTED: The full-resolution WCS is re-centered on the binned frame's sky center, i.e. the sky at full-resolution coordinate (2*small.CenterX + 0.5, 2*small.CenterY + 0.5) — because binned pixel (x, y) is the mean of full pixels (2x, 2y)..(2x+1, 2y+1), its center sits at (2x + 0.5, 2y + 0.5); for Width = 2w+1 that is full pixel w - 0.5
ACTUAL: The shift is computed as full.CenterX - (2*small.CenterX + 0.5) and then added to full.CenterX, giving a new center at 2*full.CenterX - (2*small.CenterX + 0.5) (line 148 evaluates full.PixelToSky(full.CenterX + shiftX, ...)); for Width = 2w+1 that is pixel w + 0.5 instead of w - 0.5 — exactly 1 full-resolution pixel wrong (e.g. 5x5: center placed at pixel 2.5 instead of 1.5), while the matched stars' RA/Dec from the binned solution are correct, so Wcs.SkyToPixel on a matched star is 1 pixel off and anything aligned to the WCS inherits that offset; even sides are fine because there the shift is 0 and the branch is skipped
```

### Q-206

```text
SUMMARY: On a computer with a locale that uses digit grouping (e.g. German), a failed solve's message shows the star counts with thousands separators, so "1.234 catalog stars" is read as one point two three four
METHOD: SolveFromStars
LINE: $"No match: {detected.Count} image stars, {stars.Count} catalog stars, best agreement {best} stars. Check the position and scale."
INPUT: Any NoMatch result where the catalog cone holds 1000+ stars (routine: the default 3-degree search radius around a rich field of view returns thousands of catalog stars), with the machine language set to German or French
CALLER: SkyFrameSolver.SolveAsync in src/Starcross.App.Core/Display/SkyFrameSolver.cs via Solve, and the ReferenceSky stage in src/Starcross.Pipeline/Stages/ReferenceSky.cs (line 138), which call SolveFromStars
EXPECTED: The counts are written as plain invariant integers, "1234 catalog stars"
ACTUAL: C# string interpolation formats the interpolated ints with CultureInfo.CurrentCulture, so in de-DE the user-facing message reads "No match: 25 image stars, 1.234 catalog stars, best agreement 6 stars" (fr-FR: "1 234"), with the grouping mark where a decimal point is expected in that locale
```

## src/Starcross.App.Core/Display/ColorForDisplay.cs

Checked: src/Starcross.App.Core/Display/ColorForDisplay.cs @ a122552d9b51b309c9e22bab08084ac8c4f761e3
2026-12-20 13:13, qwen3.8:27b, commit cef9b7df, 4.3 min, 0 reported

## src/Starcross.Cli/Program.Common.cs

Checked: src/Starcross.Cli/Program.Common.cs @ 5a92b0432f020098402421b57a8de73df8e925a1
2026-12-20 13:20, qwen3.8:27b, commit cef9b7df, 7.5 min, 0 reported

## src/Starcross.App.Core/About.cs

Checked: src/Starcross.App.Core/About.cs @ 4d633d10243e2745cd5d11ba535d6bf04af880c6
2026-12-20 13:23, qwen3.8:27b, commit cef9b7df, 2.9 min, 1 reported

### Q-207

```text
SUMMARY: In an ordinary build the About dialog's first line reads "Version " with nothing after it, so the user sees an empty version.
METHOD: Text
LINE: VersionOf(typeof(About).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty))
INPUT: Build and run the app the way the repo documents (a plain `dotnet build`/`dotnet run`; nothing in any csproj, props file, or workflow sets `Version` or `InformationalVersion`), then open the About dialog.
CALLER: src/Starcross.App/Views/MainWindow.xaml.cs, OnAbout (line 359, `var dialog = Dialog(About.Text);`)
EXPECTED: The dialog shows a version number after "Version " — the repo's own test (tests/Starcross.App.Core.Tests/AboutTests.cs:19) requires the first line to match `^Version \d+\.\d+\.\d+` — so a version-less build should still fall back to a real version (the assembly's `Assembly.Version` is always present, e.g. "1.0.0.0"), not an empty one.
ACTUAL: The SDK emits `AssemblyInformationalVersionAttribute` only when a build sets `Version`/`InformationalVersion`, so `GetCustomAttribute<AssemblyInformationalVersionAttribute>()` returns null, the `?? string.Empty` fallback fires, `VersionOf("")` returns `""`, and `About.Text` begins with `"Version " + "\n\n"` — the dialog's first line is the label "Version " with a blank version.
```

## src/Starcross.Denoise/DenoiseOutcomes.cs

Checked: src/Starcross.Denoise/DenoiseOutcomes.cs @ d224398d3e6ac40e6266e67a7fe8e8f576ad41b0
2026-12-20 13:27, qwen3.8:27b, commit cef9b7df, 4.3 min, 0 reported

## src/Starcross.Export/ExportOptions.cs

Checked: src/Starcross.Export/ExportOptions.cs @ b88f29e87198c9a372b65adc65ff9ae2f51df09e
2026-12-20 13:30, qwen3.8:27b, commit cef9b7df, 2.4 min, 0 reported

## src/Starcross.Pipeline/HardwareText.cs

Checked: src/Starcross.Pipeline/HardwareText.cs @ 3ad2def0baf842e910c6ac362b290a3e5c55e946
2026-12-20 13:31, qwen3.8:27b, commit cef9b7df, 1.3 min, 1 reported

### Q-208

```text
SUMMARY: On a computer whose language setting uses a comma for numbers, the support report's "Free memory" line shows a comma decimal separator even though the code explicitly asks for the invariant format.
METHOD: Build
LINE:             ? string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024 * 1024):0.0} GB")
INPUT: A Windows machine with a German locale (CurrentCulture = de-DE) and 3.5 GB (3,758,096,384 bytes) of physical memory free, running the support-bundle command
CALLER: Bundle in src/Starcross.Cli/Program.Diagnostics.cs (line 68), which calls HardwareText.Build(services.Devices) with the default Windows probe
EXPECTED: The line reads "Free memory: 3.5 GB", with the invariant decimal point the explicit CultureInfo.InvariantCulture argument is there to force
ACTUAL: It reads "Free memory: 3,5 GB" — the interpolated string is formatted with the current culture before string.Create ever sees it, so the IFormatProvider argument passed to string.Create(IFormatProvider, ReadOnlySpan<char>) is ignored and the "0.0" format applies the machine's decimal separator.
```

## src/Starcross.Core/Diagnostics/SessionHeader.cs

Checked: src/Starcross.Core/Diagnostics/SessionHeader.cs @ 578181fc798d8af0836fb378e1e1020904904a12
2026-12-20 13:37, qwen3.8:27b, commit cef9b7df, 5.7 min, 0 reported

## src/Starcross.Debayer/DisplayDebayer.cs

Checked: src/Starcross.Debayer/DisplayDebayer.cs @ 12a6abfb8fccf60054b2c38e5ca8255552a986de
2026-12-20 13:40, qwen3.8:27b, commit cef9b7df, 2.6 min, 1 reported

### Q-209

```text
SUMMARY: Debayering a very large mosaic for the color preview crashes with a bogus "negative array size" error instead of producing the picture.
METHOD: Debayer (LightDebayerer.Debayer, which DisplayDebayer.Debayer delegates to)
LINE:         var planar = new byte[3 * size * sizeof(float)];
INPUT: a 14000 x 14000 single-plane Float32 mosaic (196,000,000 pixels, finite values, any valid BayerPattern) requested for the color display
CALLER: Debayer in src/Starcross.App.Core/Display/ColorForDisplay.cs (calls DisplayDebayer.Debayer, which calls LightDebayerer.Debayer)
EXPECTED: allocate the 2,352,000,000-byte (3 x 196,000,000 x 4) three-channel planar buffer and return the color frame; if not enough memory is available, fail with a normal out-of-memory error
ACTUAL: the size is computed in 32-bit int arithmetic (size = width * height is int, and 3, size, and sizeof(float) are all int): 3 x 196,000,000 x 4 = 2,352,000,000 exceeds int.MaxValue (2,147,483,647) and wraps to -1,942,967,296, so the allocation throws NegativeArraySizeException even when more than 2.4 GB is free; the overflow happens for any mosaic of roughly 179 million pixels or more, and the identical expression also occurs in LightDebayerer.BuildFrame (line 91), reached by the full debayer path
```

## src/Starcross.App.Core/Abstractions.cs

Checked: src/Starcross.App.Core/Abstractions.cs @ abc0d43e62ff5ad2a76f54000970c7b604c441db
2026-12-20 13:44, qwen3.8:27b, commit cef9b7df, 4.4 min, 0 reported

## src/Starcross.App.Core/Projects/MosaicRepairCoordinator.cs

Checked: src/Starcross.App.Core/Projects/MosaicRepairCoordinator.cs @ c70733fff41d12351a82bf811a274c169b5b25d5
2026-12-20 13:50, qwen3.8:27b, commit cef9b7df, 6.3 min, 3 reported

### Q-210

```text
SUMMARY: Undoing a pattern repair does not bring back the "file does not state its Bayer pattern" warning, so the warnings list is empty even though the project no longer records a pattern for that file
METHOD: UndoPatternRepairAsync
LINE: project.Id, [.. project.MosaicOverrides.Entries.Select(e => (e.Key, (BayerPattern?)null, (BayerPattern?)e.Value))], null);
INPUT: A project with one light, a.fits, whose header states no Bayer pattern; the warning "a.fits does not state its Bayer pattern" is shown. The user repairs it (RGGB recorded, warning disappears). The user then hand-edits the .starcross project file, changing the recorded pattern for a.fits from RGGB to GRBG. The user clicks Undo.
CALLER: OnUndoPatternRepair in src/Starcross.App/Views/ProjectView.xaml.cs (line 84); the repair itself was entered through RepairAsync, called from RepairAsync in src/Starcross.App.Core/Messages/WarningsViewModel.cs
EXPECTED: The recorded pattern for a.fits is removed and the warning about a.fits reappears in the warnings list, as it does on the ordinary undo path, since the project is back in exactly the pre-repair state
ACTUAL: The top record no longer applies (the pattern is GRBG, not RGGB), so the fallback synthesizes a record with Warning set to null and clears the cleared stack's records, which held the only reference to the warning; the pattern is removed but nothing restores the warning, so it stays hidden and the warnings list remains empty
```

### Q-211

```text
SUMMARY: When the undo cannot be saved, the repair is silently dropped from the undo and redo history, so the warning behind it can never be brought back again
METHOD: UndoPatternRepairAsync
LINE: repair = _repairsMade.Pop();
INPUT: A project with a light, a.fits, stating no Bayer pattern; the warning is shown. The user repairs it (RGGB recorded, warning hidden). The drive or folder holding the project's .starcross file then becomes unwritable (for example a removable drive is disconnected), and the user clicks Undo.
CALLER: OnUndoPatternRepair in src/Starcross.App/Views/ProjectView.xaml.cs (line 84); the failed save is produced by SavePatterns in src/Starcross.App.Core/ShellViewModel.cs (line 567), which returns false when SetMosaicOverrides cannot write the project
EXPECTED: The undo is not applied, the save failure is reported, and the repair stays available: a later successful undo removes the pattern and restores the warning
ACTUAL: The record is popped from _repairsMade before savePatterns is attempted, and on the failure path it is returned without being pushed to _repairsUndone, so it is gone from both stacks; the project is unchanged, but every later undo takes the fallback path, whose record has no warning, so the warning about a.fits is never shown again
```

### Q-212

```text
SUMMARY: After redoing a repair, a warning that a run raised in the meantime about the same file stays in the warnings list even though the pattern is recorded again
METHOD: RedoPatternRepairAsync
LINE: messages.Supersede(m => ReferenceEquals(m.Message, warning.Message));
INPUT: A project with a light, a.fits, stating no Bayer pattern; the warning (message W1) is shown. The user repairs it (RGGB recorded, W1 hidden), then undoes it (W1 back). The user then runs the pipeline: the run raises the same warning as a new message (W2) and supersedes W1. The user clicks Redo.
CALLER: OnRedoPatternRepair in src/Starcross.App/Views/ProjectView.xaml.cs (line 93)
EXPECTED: The pattern is recorded again and the "a.fits does not state its Bayer pattern" warning is removed from the warnings list, as the repair flow does when it completes (it supersedes the warning it repaired)
ACTUAL: The redo supersedes only the exact Message instance captured at repair time (W1); the run's new message W2 is a different instance and remains current, so the warnings list and the step markers still show the warning although the pattern is recorded again
```

## src/Starcross.App.Core/Playback/PlaybackCoordinator.cs lines 1-300

Checked: src/Starcross.App.Core/Playback/PlaybackCoordinator.cs lines 1-300 @ 114dd5fe5d7f658bf59dfd43604df25ab125f0da
2026-12-20 13:56, qwen3.8:27b, commit cef9b7df, 6 min, 1 reported

### Q-213

```text
SUMMARY: Playback can show the frames in the wrong order, so a frame taken first plays after a frame taken later.
METHOD: PlaybackList
LINE: `v => v.UtcTime ?? (v.LocalTime is { } local ? new DateTimeOffset(DateTime.SpecilyKind(local, DateTimeKind.Unspecified), TimeSpan.Zero) : (DateTimeOffset?)null),`
INPUT: Project step, camera's clock set to local time at a UTC+2 site. Two light frames in the project inventory: `001.fit` with `UtcTime` 2026-03-01T22:00Z (taken second) and `002.fit` with no `UtcTime` but `LocalTime` 2026-03-01 23:30 (camera clock reading, actually taken at 21:30Z, first). User selects both frames and presses Play.
CALLER: `OfferPlayback` in `src/Starcross.App.Core/Playback/PlaybackCoordinator.cs` (line 151, `_playbackList = isRunning ? [] : PlaybackList();`), which feeds the list to `PlaybackFrames.For`
EXPECTED: Frames play in the order they were taken (`002.fit` at 21:30Z first, then `001.fit` at 22:00Z), per the list's ordering contract (`OrderBy(f => f.Taken)` in `PlaybackFrames.Listed`).
ACTUAL: `002.fit`'s camera local-clock reading 23:30 is stamped with `TimeSpan.Zero`, i.e. treated as 23:30 UTC, while `001.fit` keeps its true 22:00Z; the two `Taken` values are on different time scales, so `001.fit` plays first and `002.fit` second — the reverse of the order the frames were actually taken. This contradicts the codebase's own treatment of `LocalTime` as the camera's local clock (`NightResolver.LocalTimeOf`, FrameValues.cs:33 "The clock time the camera wrote, with no zone").
```

## src/Starcross.App.Core/Playback/PlaybackCoordinator.cs lines 301-370

Not checked, to be tried again: 2026-12-20 14:08, qwen3.8:27b, commit cef9b7df, 12.1 min

```text
API Error: Claude's response exceeded the 128000 output token maximum. To configure this behavior, set the CLAUDE_CODE_MAX_OUTPUT_TOKENS environment variable.
```

## src/Starcross.Tone/Results.cs

Checked: src/Starcross.Tone/Results.cs @ f560064b580d34fd5264062e83fa484bf1de02ea
2026-12-20 14:14, qwen3.8:27b, commit cef9b7df, 5.6 min, 0 reported
