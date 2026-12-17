using MarsTown.Projects.Settings;

namespace MarsTown.Projects.Tests.Harness;

/// <summary>A settings store in memory that counts its reads and writes; <see cref="State"/> is what a read reports.</summary>
public sealed class CountingSettings : ISettingsStore
{
    public ProjectSettings Current { get; set; } = ProjectSettings.Default;

    public SettingsState State { get; set; } = SettingsState.Valid;

    public int Reads { get; private set; }

    public int Writes { get; private set; }

    public SettingsRead Read()
    {
        Reads++;
        return new(State, State == SettingsState.Valid ? Current : ProjectSettings.Default);
    }

    public SettingsWrite Write(ProjectSettings settings)
    {
        Writes++;
        Current = settings;
        State = SettingsState.Valid;
        return new SettingsWrite(true, null);
    }
}
