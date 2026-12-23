using MarsTown.Game.Menu;
using MarsTown.Projects;
using MarsTown.Projects.Settings;
using MarsTown.Store;

namespace MarsTown.Game;

/// <summary>The game's environment on this machine, which only the shell can build because it opens the window (moved from GameEnvironment.ForMachine).</summary>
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
}
