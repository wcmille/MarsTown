using MarsTown.Game.Menu;
using MarsTown.Projects;
using MarsTown.Projects.Settings;
using MarsTown.Sound;
using MarsTown.Store;

namespace MarsTown.Game;

/// <summary>The game's environment and sound on this machine, which only the shell can build because they open the window and the audio device (moved from GameEnvironment.ForMachine and GameSound.ForMachine).</summary>
public static class MachineEnvironment
{
    /// <summary>This machine: %LOCALAPPDATA%\MarsTown, the disk, the current directory, the system clock and a real window.</summary>
    public static GameEnvironment Create()
    {
        var cli = Path.Combine(AppContext.BaseDirectory, "marstown.dll");
        return new GameEnvironment(
            () => SettingsStore.ForMachine(PhysicalProjectFileSystem.Instance),
            PhysicalProjectFileSystem.Instance,
            Environment.CurrentDirectory,
            new SystemClock(),
            File.Exists(cli) ? cli : null,
            menu =>
            {
                using var window = new MapWindow(menu);
                window.Run();
            })
        {
            Work = BackgroundWork.Instance,
        };
    }

    /// <summary>The sound of this machine: the settings in %LOCALAPPDATA%\MarsTown (015 D7) and MonoGame's device (D2).</summary>
    public static GameSound Sound() =>
        new(new SoundSettingsFile(SettingsStore.DefaultFolder()), () => new MonoGameAudio(SoundBank.Create(SoundTable.Default)));
}
