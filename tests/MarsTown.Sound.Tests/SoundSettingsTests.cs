namespace MarsTown.Sound.Tests;

/// <summary>015 US3, FR-008, D4, D5, D7: mute, volume and the settings file in a temporary folder.</summary>
public sealed class SoundSettingsTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-sound-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Muted_at_half_volume_by_default()
    {
        Assert.Equal(new SoundSettings(true, 50), SoundSettings.Default);
        Assert.Equal(0f, SoundSettings.Default.Volume);
    }

    [Fact]
    public void Toggle_and_volume()
    {
        var on = SoundSettings.Default.Toggled();
        Assert.False(on.Muted);
        Assert.Equal(0.5f, on.Volume);
        Assert.True(on.Toggled().Muted);
        Assert.Equal(0.4f, (on with { VolumePercent = 40 }).Volume);
    }

    [Fact]
    public void Wheel_steps_are_ten_percent_and_held_to_0_to_100()
    {
        var on = new SoundSettings(false, 50);
        Assert.Equal(60, on.Stepped(1).VolumePercent);
        Assert.Equal(30, on.Stepped(-2).VolumePercent);
        Assert.Equal(100, on.Stepped(9).VolumePercent);
        Assert.Equal(0, on.Stepped(-9).VolumePercent);
        Assert.True(SoundSettings.Default.Stepped(1).Muted);
    }

    [Fact]
    public void A_write_is_read_back_after_a_restart()
    {
        // US3 sc.3, SC-005: the state is as left.
        Assert.True(new SoundSettingsFile(folder).Write(new SoundSettings(false, 70)));
        Assert.Equal(new SoundSettings(false, 70), new SoundSettingsFile(folder).Read());
        Assert.True(new SoundSettingsFile(folder).Write(new SoundSettings(true, 70)));
        Assert.Equal(new SoundSettings(true, 70), new SoundSettingsFile(folder).Read());
    }

    [Fact]
    public void Writes_only_the_one_file_in_its_folder()
    {
        var file = new SoundSettingsFile(folder);
        file.Write(new SoundSettings(false, 20));
        Assert.Equal([Path.Combine(folder, "sound.json")], Directory.GetFileSystemEntries(folder));
        Assert.Equal(Path.Combine(folder, "sound.json"), file.FilePath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1, 2]")]
    [InlineData("{\"muted\": \"yes\", \"volume\": 50}")]
    [InlineData("{\"muted\": false, \"volume\": 55}")]
    [InlineData("{\"muted\": false, \"volume\": 500}")]
    public void A_missing_or_bad_file_reads_as_the_default(string? text)
    {
        if (text is not null)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "sound.json"), text);
        }

        Assert.Equal(SoundSettings.Default, new SoundSettingsFile(folder).Read());
    }

    [Fact]
    public void A_write_that_cannot_be_done_returns_false()
    {
        Directory.CreateDirectory(folder);
        var blocked = Path.Combine(folder, "blocked");
        File.WriteAllText(blocked, "a file where the folder should be");
        Assert.False(new SoundSettingsFile(blocked).Write(new SoundSettings(false, 50)));
    }
}
