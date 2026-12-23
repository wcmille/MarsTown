using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>The map and beacons of a project folder, as the launch and the menu's switch build them (moved from Program).</summary>
public static class ProjectParts
{
    /// <summary>
    /// The window's parts for a folder. First runs 003's status sync once, before the first draw: the game's one write,
    /// through the store port (004 FR-015, 003 FR-014). It does nothing, and shows no error, without a repository, a
    /// store or a readable store; the render commands never call this.
    /// </summary>
    public static (MapSession Session, Desk.BeaconController? Beacons) Launch(string folder, Store.IClock clock) =>
        Launch(folder, clock, Store.RepositoryLocator.TryLocate);

    /// <summary>As above, finding the folder's repository through <paramref name="locate"/>.</summary>
    public static (MapSession Session, Desk.BeaconController? Beacons) Launch(string folder, Store.IClock clock, Func<string, Store.RepositoryInfo?> locate)
    {
        ArgumentNullException.ThrowIfNull(locate);
        var repository = FolderCheck.Check(folder, Colony.Sources.SpecLayout.HasSpecs) is null ? locate(folder) : null;
        Colony.GameStatusSync.Run(folder, repository, clock);
        var parts = For(folder, clock, repository);
        return (parts.Map, parts.Beacons);
    }

    /// <summary>The map of a folder and its beacons, whose open panel refreshes from the map's reads (006 US6).</summary>
    public static Menu.ProjectSession For(string folder, Store.IClock clock) =>
        For(folder, clock, FolderCheck.Check(folder, Colony.Sources.SpecLayout.HasSpecs) is null ? Store.RepositoryLocator.TryLocate(folder) : null);

    /// <summary>As above with the folder's repository already located (null: none). The folder is composed once: the map and the beacons share its store and beacon registry.</summary>
    public static Menu.ProjectSession For(string folder, Store.IClock clock, Store.RepositoryInfo? repository)
    {
        var composed = Composition.ComposedFolder.Open(folder, clock, repository);
        var map = MapSession.ForFolder(composed);
        var beacons = Desk.BeaconController.ForFolder(composed);
        beacons?.Follow(map);
        return new Menu.ProjectSession(map, beacons);
    }
}
