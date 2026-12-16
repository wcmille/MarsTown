using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Store;

namespace MarsTown.Aliens;

/// <summary>
/// Adds the <c>aliens</c> section and one <c>alien</c> object per shape to the colony JSON through 003's contributor
/// hook (contracts/aliens-colony-json.md). Reads only; a store that cannot be read adds nothing.
/// </summary>
public sealed class AlienContributor(ColonyStore store) : IColonyContributor
{
    public const string Key = "aliens";

    public string Name => Key;

    public ColonyStore Store { get; } = store;

    public void Contribute(ColonyContext context, ColonyExtensions extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        var view = AlienSiteLayout.Build(AlienProjector.Project(StoreEventReader.Read(Store)));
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
}
