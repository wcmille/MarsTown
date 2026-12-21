## Q-104
VERDICT: NOT REAL
FIXED: none
REASON: On current .NET, Path.GetFullPath does not throw for `|` and the like; a test with `image convert in.fits "out|name.fits"` and another with the illegal character in the input both gave a clean error and no crash report (exit not 0, no "unexpected problem").

## Q-105
VERDICT: REAL
FIXED: bcd00bec
REASON: CliBadInputTests.A_blank_saved_interim_folder_does_not_stop_every_command ("" and "   ") was red: `working-folder` printed "Starcross stopped because of an unexpected problem" (WorkingFolder.UseRoot throws on blank). The preferences loader now reads a blank interim folder as none.

## Q-106
VERDICT: NOT REAL
FIXED: none
REASON: MetadataMapper.Date parses with DateTimeStyles.AdjustToUniversal, so the stored DateTimeOffset is already UTC and the literal Z is correct.

## Q-107
VERDICT: REAL
FIXED: 0584e547
REASON: CliBadInputTests.ExportCompression_ignores_spaces_around_the_name was red: error `" deflate " is not a TIFF compression`. The value is now trimmed, like --format and --crop.

## Q-108
VERDICT: NOT REAL
FIXED: none
REASON: .NET Core and later have no 260-character limit in Path.GetFullPath (it throws only for paths over about 32,000 characters, which File.Exists would already have reported as missing), so RunExport cannot reach the exception.

## Q-109
VERDICT: NOT REAL
FIXED: none
REASON: --quality is documented as the JPEG quality (contracts/cli.md: "JPEG quality (default 92)"; spec: "JPEG quality only for JPEG"), and it is checked when the format is JPEG. Refusing it for other formats would be a new design decision, not a defect; the developer could ask for it.

## Q-133
VERDICT: REAL
FIXED: 9b29a0a3
REASON: CliBadInputTests.AsteroidExport_names_a_project_file_that_cannot_be_read was red: output "Starcross stopped because of an unexpected problem" for a garbage .starcross file; ProjectFile.Open was outside any try. It now prints `error: ...` and exits 1.
OTHER: 9b29a0a3 an unknown --format on `asteroid export` threw an unhandled ArgumentException the same way; it is now an `error:` line, exit 1 (test AsteroidExport_refuses_an_unknown_format_without_a_crash_report; its red run was not observed separately, from reading the code: the throw is outside the try).

## Q-134
VERDICT: NOT REAL
FIXED: none
REASON: A test exporting with --output set to an existing directory gave a clean error and exit 1, no crash report; the exporter already turns that failure into a handled one.
