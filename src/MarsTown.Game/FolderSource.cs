using System.Text.Json.Nodes;
using MarsTown.Aliens;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;
using MarsTown.Presence;
using MarsTown.Store;

namespace MarsTown.Game;

/// <summary>
/// Reads a project folder for the window: 003's colony with the folder's store, and presence (feature 005) and the
/// aliens (feature 009) and the findings (feature 014) added through their contributors, and 006's desk section, whose
/// beacons the map draws (006 US6). Without a git repository there is no store, so only the desk (its Draft specs).
/// It only reads.
/// </summary>
public sealed class FolderSource
{
    private readonly string folder;
    private readonly ColonyStore? store;
    private readonly StoreReader? reader;
    private readonly PresenceContributor? presence;
    private readonly AlienContributor? aliens;
    private readonly Workplaces.WorkplaceContributor? workplaces;
    private readonly IClock clock;

    /// <summary>The folder's colony; a dead alien's body leaves when its fix is on the folder's main (009 US6).</summary>
    public FolderSource(string folder, IClock clock)
        : this(folder, clock, new GitMainHistory(folder))
    {
    }

    /// <summary>As above with the given main history (009 US6); null hides no body.</summary>
    public FolderSource(string folder, IClock clock, IMainHistory? main)
        : this(folder, clock, RepositoryLocator.TryLocate(folder), main)
    {
    }

    /// <summary>As above with the folder's repository already located (null: none), so it is not located again (performance).</summary>
    public FolderSource(string folder, IClock clock, RepositoryInfo? repository, IMainHistory? main)
    {
        ArgumentNullException.ThrowIfNull(clock);
        this.folder = folder;
        this.clock = clock;
        if (repository is not null)
        {
            store = new ColonyStore(repository, clock);
            reader = new StoreReader(store);
            presence = new PresenceContributor(store, clock);
            aliens = new AlienContributor(store, main, Directory.Exists);
            workplaces = new Workplaces.WorkplaceContributor(store);
        }
    }

    /// <summary>How many rows the folder's store has read for this source, for its callers' bounds (performance); 0 without a store.</summary>
    public long StoreRowsRead => store?.RowsRead ?? 0;

    /// <summary>True when the folder has a store, so <see cref="Presence"/> has snapshots.</summary>
    public bool HasPresence => presence is not null;

    public ColonySnapshot Colony()
    {
        try
        {
            var desk = new MarsTown.Desk.DeskContributor(Desk.BeaconController.Registry(), folder, store);
            var colony = store is null
                ? ColonyOpener.Open(folder, store: null, [desk])
                : ColonyOpener.Open(folder, reader, [presence!, aliens!, workplaces!, desk]);
            var snapshot = new ColonySnapshot(ColonyJson.Write(colony), HistoryJson());
            return snapshot with { Farm = Farm(Scene.SceneBuilder.FarmTiles(snapshot.View)) };
        }
        catch (NoSpecsException)
        {
            return new ColonySnapshot("", "");
        }
    }

    /// <summary>
    /// Feature 8's farm from the folder's CodeMetrics report, stale after a failed Start new day, laid out in the farm's area for
    /// <paramref name="tiles"/>, the farm's width and depth on the map (008 FR-020, FR-022); it only reads.
    /// </summary>
    private Scene.FarmLayer Farm((int Width, int Depth) tiles)
    {
        var area = FarmNow.AreaFor(tiles.Width, tiles.Depth);
        var events = store is null ? null : new StoreGameEvents(store);
        try
        {
            return FarmLayers.From(FarmNow.Read(folder, new ReportReader(), events, clock, area));
        }
        catch (StoreException)
        {
            return FarmLayers.From(FarmNow.Read(folder, new ReportReader(), null, clock, area));
        }
    }

    /// <summary>The last history read, kept with the store's newest event and the limit it was read at.</summary>
    private (NewestEvent Newest, int? Limit, string Json)? lastHistory;

    /// <summary>The store's event history as rows for the ticker; none when there is no readable store.</summary>
    private string HistoryJson() => HistoryJson(limit: null);

    /// <summary>
    /// The latest <paramref name="limit"/> events of the store's history as rows, oldest first, for the ticker and the
    /// sound code (perf G9); null gives the whole history. None when there is no readable store.
    /// </summary>
    public string HistoryJson(int? limit)
    {
        if (store is null)
        {
            return "";
        }

        try
        {
            return store.ReadTogether(reads =>
            {
                // Events are never updated or deleted: while the newest is the same, so is the history (perf D1).
                var newest = reads.NewestEvent();
                if (newest is not null && lastHistory is { } last && last.Newest == newest && last.Limit == limit)
                {
                    return last.Json;
                }

                var json = new JsonArray([.. reads.History(new HistoryFilter { Limit = limit }).Rows.Select(r => r.DeepClone())]).ToJsonString();
                lastHistory = newest is null ? null : (newest, limit, json);
                return json;
            });
        }
        catch (StoreException)
        {
            return "";
        }
    }

    /// <summary>The presence snapshot written into the latest colony read; an empty one before any.</summary>
    public PresenceSnapshot Presence() => presence?.LastSnapshot ?? new PresenceSnapshot(DateTimeOffset.MinValue, [], []);
}
