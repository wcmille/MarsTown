using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Store;

namespace MarsTown.Aliens;

/// <summary>
/// Adds the <c>aliens</c> section and one <c>alien</c> object per shape to the colony JSON through 003's contributor
/// hook (contracts/aliens-colony-json.md). Reads only; a store that cannot be read adds nothing.
/// </summary>
public sealed class AlienContributor(ColonyStore store, IMainHistory? main = null, Func<string, bool>? worktreeExists = null) : IColonyContributor
{
    public const string Key = "aliens";

    public string Name => Key;

    public ColonyStore Store { get; } = store;

    /// <summary>Where the fix commits are looked up (US6); null hides nothing.</summary>
    public IMainHistory? Main { get; } = main;

    /// <summary>Tells whether a worktree folder is still there; a Floyd hunting in a gone one is home. Null treats all as there.</summary>
    public Func<string, bool>? WorktreeExists { get; } = worktreeExists;

    public void Contribute(ColonyContext context, ColonyExtensions extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        var rows = StoreEventReader.Read(Store);
        var colony = AlienProjector.Project(rows, null, WorktreeExists);
        if (Landed(colony) is { Count: > 0 } landed)
        {
            colony = AlienProjector.Project(rows, landed, WorktreeExists);
        }

        var view = AlienSiteLayout.Build(colony);
        if (!view.IsShown)
        {
            return;
        }

        extensions.SetTopLevel(Key, view.ToJson());
        foreach (var shape in view.Sites.SelectMany(s => s.Shapes))
        {
            extensions.AddObject(new MapObject($"{ObjectKinds.Alien}:{shape.AlienId}", ObjectKinds.Alien, PlaceTypes.AlienAttackSite, shape.AlienId));
        }
    }

    /// <summary>
    /// The dead aliens' fix commits that are on main (US6): asked once, only when a dead alien has one. No port, a null
    /// answer or a failure hides nothing and is never shown as an error (R18).
    /// </summary>
    private IReadOnlySet<string>? Landed(AlienColony colony)
    {
        var commits = colony.Aliens
            .Where(a => a.State == AlienState.Dead)
            .Select(a => a.FixCommit)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (Main is null || commits.Count == 0)
        {
            return null;
        }

        try
        {
            return Main.OnMain(commits);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return null;
        }
    }
}
