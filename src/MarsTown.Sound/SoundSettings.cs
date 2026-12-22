using System.Text.Json;
using System.Text.Json.Nodes;

namespace MarsTown.Sound;

/// <summary>Mute and volume (015 FR-008): muted at 50 percent by default (D4); the volume moves in steps of 10 percent (D5).</summary>
public sealed record SoundSettings(bool Muted, int VolumePercent)
{
    public const int Step = 10;

    public const int MaxPercent = 100;

    public static SoundSettings Default { get; } = new(true, 50);

    /// <summary>The volume a sound is played at: 0 when muted, else the percent as 0 to 1.</summary>
    public float Volume => Muted ? 0 : VolumePercent / (float)MaxPercent;

    /// <summary>Mute on or off.</summary>
    public SoundSettings Toggled() => this with { Muted = !Muted };

    /// <summary>The volume <paramref name="steps"/> steps up (down when negative), held to 0 to 100.</summary>
    public SoundSettings Stepped(int steps) => this with { VolumePercent = Math.Clamp(VolumePercent + (Math.Clamp(steps, -MaxPercent, MaxPercent) * Step), 0, MaxPercent) };

    /// <summary>True for a volume the control can show: 0 to 100 in steps of 10.</summary>
    public static bool IsValidPercent(int percent) => percent is >= 0 and <= MaxPercent && percent % Step == 0;
}

/// <summary>
/// The settings file (015 D7): <c>sound.json</c> in the given folder, which the game sets to %LOCALAPPDATA%\MarsTown and
/// tests to a temporary folder. A read never throws; a missing or bad file reads as the default.
/// </summary>
public sealed class SoundSettingsFile(string folder)
{
    public const string FileName = "sound.json";

    private const int Version = 1;

    private readonly string folder = folder ?? throw new ArgumentNullException(nameof(folder));

    public string FilePath => Path.Combine(folder, FileName);

    public SoundSettings Read()
    {
        try
        {
            if (JsonNode.Parse(File.ReadAllText(FilePath)) is JsonObject json
                && json["muted"] is JsonValue muted && muted.TryGetValue<bool>(out var isMuted)
                && json["volume"] is JsonValue volume && volume.TryGetValue<int>(out var percent)
                && SoundSettings.IsValidPercent(percent))
            {
                return new SoundSettings(isMuted, percent);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
        }

        return SoundSettings.Default;
    }

    /// <summary>Writes through a temporary file, creating the folder; false when it could not.</summary>
    public bool Write(SoundSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var json = new JsonObject { ["version"] = Version, ["muted"] = settings.Muted, ["volume"] = settings.VolumePercent };
        var temporary = FilePath + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(temporary, json.ToJsonString());
            File.Move(temporary, FilePath, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
