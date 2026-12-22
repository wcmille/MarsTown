using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MarsTown.Projects.Settings;

/// <summary>
/// <c>settings.json</c> in a folder, by default %LOCALAPPDATA%\MarsTown (data-model.md, contracts/settings-file.md).
/// A read never writes and never throws; a write goes through <c>settings.json.tmp</c> and keeps unknown fields
/// (FR-013); a file that could not be read or is newer is kept as <c>settings.json.bad</c> by the next write (D10).
/// </summary>
public sealed class SettingsStore(string folder, IProjectFileSystem fs) : ISettingsStore
{
    public const int Version = 1;
    public const int MaxFileBytes = 64 * 1024;
    public const int MaxStringLength = 1024;

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>A key given twice makes the file unreadable.</summary>
    private static readonly JsonDocumentOptions StrictJson = new() { AllowDuplicateProperties = false };

    public string FilePath => Path.Combine(folder, "settings.json");

    /// <summary>The settings of this machine: %LOCALAPPDATA%\MarsTown (the variable first, so a child process can be pointed elsewhere).</summary>
    public static SettingsStore ForMachine(IProjectFileSystem fs) => new(DefaultFolder(), fs);

    public static string DefaultFolder()
    {
        var local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
        return Path.Combine(
            string.IsNullOrEmpty(local) ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) : local,
            "MarsTown");
    }

    public SettingsRead Read()
    {
        var (state, json) = Load();
        return state == SettingsState.Valid
            ? new SettingsRead(state, new ProjectSettings(
                string.IsNullOrEmpty(StringOf(json!, "root")) ? ProjectSettings.DefaultRoot : StringOf(json!, "root")!,
                NullIfEmpty(StringOf(json!, "project")),
                NullIfEmpty(StringOf(json!, "cli"))))
            : new SettingsRead(state, ProjectSettings.Default);
    }

    public SettingsWrite Write(ProjectSettings settings)
    {
        try
        {
            var (state, json) = Load();
            if (state is SettingsState.Unreadable or SettingsState.Newer)
            {
                fs.Copy(FilePath, FilePath + ".bad", overwrite: true);
            }

            var document = state == SettingsState.Valid ? json! : [];
            document["version"] = Version;
            document["root"] = settings.Root;
            Set(document, "project", settings.Project);
            Set(document, "cli", settings.Cli);

            fs.CreateDirectory(folder);
            var temporary = FilePath + ".tmp";
            fs.WriteAllBytes(temporary, Utf8.GetBytes(document.ToJsonString(Indented)));
            fs.Move(temporary, FilePath, overwrite: true);
            return new SettingsWrite(true, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new SettingsWrite(false, e.Message);
        }
    }

    private (SettingsState State, JsonObject? Json) Load()
    {
        if (!fs.FileExists(FilePath))
        {
            return (SettingsState.Missing, null);
        }

        try
        {
            if (fs.FileLength(FilePath) > MaxFileBytes)
            {
                return (SettingsState.Unreadable, null);
            }

            ReadOnlySpan<byte> bytes = fs.ReadAllBytes(FilePath);
            if (bytes is [0xEF, 0xBB, 0xBF, .. var rest])
            {
                bytes = rest;
            }

            if (JsonNode.Parse(bytes, documentOptions: StrictJson) is not JsonObject json
                || json["version"] is not JsonValue version
                || !version.TryGetValue<int>(out var number))
            {
                return (SettingsState.Unreadable, null);
            }

            if (number > Version)
            {
                return (SettingsState.Newer, null);
            }

            return number == Version && WellFormed(json) ? (SettingsState.Valid, json) : (SettingsState.Unreadable, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return (SettingsState.Unreadable, null);
        }
    }

    /// <summary>The known fields, when present, are strings within the length limit.</summary>
    private static bool WellFormed(JsonObject json) =>
        new[] { "root", "project", "cli" }.All(name => json[name] switch
        {
            null => true,
            JsonValue value when value.TryGetValue<string>(out var text) => text.Length <= MaxStringLength,
            _ => false,
        });

    private static string? StringOf(JsonObject json, string name) => json[name]?.GetValue<string>();

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    private static void Set(JsonObject json, string name, string? value)
    {
        if (value is null)
        {
            json.Remove(name);
        }
        else
        {
            json[name] = value;
        }
    }
}
