using MarsTown.Aliens;
using MarsTown.Colony;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Presence;
using MarsTown.Store;
using MarsTown.Workplaces;

namespace MarsTown.Composition;

/// <summary>
/// The objects of one project folder, built in one place for the game and the <c>marstown</c> command: the folder's
/// store with its reader and writer, the permission table, one beacon registry, the desk's actions, the action service
/// and the colony contributors. Without a git repository there is no store, so only the desk contributes (its Draft
/// specs) and nothing acts. Building it reads and writes nothing.
/// </summary>
public sealed class ComposedFolder
{
    private ComposedFolder(string folder, IClock clock, RepositoryInfo? repository, IMainHistory? main)
    {
        Folder = folder;
        Clock = clock;
        Table = PermissionTableOf();
        Registry = BeaconsOf();
        if (repository is null)
        {
            Contributors = [new DeskContributor(Registry, folder, null)];
            return;
        }

        var store = new ColonyStore(repository, clock);
        (Store, Reader, Writer) = (store, new StoreReader(store), new StoreWriter(store));
        Actions = new DeskActions(folder, store, Table, clock);
        Service = new ActionService(Table, folder, Reader, Writer, clock) { Handlers = DeskActHandlers.For(Actions) };
        Presence = new PresenceContributor(store, clock);
        Contributors = [Presence, new AlienContributor(store, main, Directory.Exists), new WorkplaceContributor(store), new DeskContributor(Registry, folder, store)];
    }

    /// <summary>The folder's objects, its repository located here; a dead alien's body leaves when its fix is on the folder's main (009 US6).</summary>
    public static ComposedFolder Open(string folder, IClock clock) => Open(folder, clock, RepositoryLocator.TryLocate(folder));

    /// <summary>As above with the folder's repository already located (null: none), so it is not located again.</summary>
    public static ComposedFolder Open(string folder, IClock clock, RepositoryInfo? repository) =>
        Open(folder, clock, repository, new GitMainHistory(folder));

    /// <summary>As above with the given main history (009 US6); null hides no body.</summary>
    public static ComposedFolder Open(string folder, IClock clock, RepositoryInfo? repository, IMainHistory? main)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(clock);
        return new ComposedFolder(folder, clock, repository, main);
    }

    /// <summary>003's table with the desk's rows (feature 6), as <c>act</c>, the help and the desk use it.</summary>
    public static PermissionTable PermissionTableOf() => DeskPermissions.Register(PermissionTable.Default);

    /// <summary>The game's beacon kinds: 006's three, then Xavier's suggestions and Scrooge's findings (014).</summary>
    public static BeaconRegistry BeaconsOf()
    {
        var registry = DeskBeacons.Default();
        registry.Register(new XavierSuggestionBeaconKind());
        registry.Register(new ScroogeFindingBeaconKind());
        return registry;
    }

    public string Folder { get; }

    public IClock Clock { get; }

    /// <summary>The folder's store; null without a git repository.</summary>
    public ColonyStore? Store { get; }

    public StoreReader? Reader { get; }

    public StoreWriter? Writer { get; }

    public PermissionTable Table { get; }

    /// <summary>The one beacon registry of this folder: the desk section and the beacon panel both use it.</summary>
    public BeaconRegistry Registry { get; }

    /// <summary>The desk's actions over the store; null without one.</summary>
    public DeskActions? Actions { get; }

    /// <summary>003's <c>act</c> with the desk's handlers; null without a store.</summary>
    public ActionService? Service { get; }

    /// <summary>Presence's contributor, whose last snapshot the map's ticker reads; null without a store.</summary>
    public PresenceContributor? Presence { get; }

    /// <summary>What later features add to the colony, in order: presence, the aliens, the findings, the desk.</summary>
    public IReadOnlyList<IColonyContributor> Contributors { get; }

    /// <summary>The folder's colony with every contributor, as the map shows it; read-only (no status sync).</summary>
    /// <exception cref="NoSpecsException">The folder has no <c>specs/</c>.</exception>
    public ColonyModel Colony() => ColonyOpener.Open(Folder, Reader, Contributors);

    /// <summary>003's status sync over the store; null without one.</summary>
    public StatusSync? Sync() => Reader is null || Writer is null ? null : new StatusSync(Folder, Reader, Writer, Clock);
}
