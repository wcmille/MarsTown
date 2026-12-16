using MarsTown.Colony.Contributors;
using MarsTown.Desk.Beacons;
using MarsTown.Store;

namespace MarsTown.Desk;

/// <summary>Adds the <c>desk</c> section to the colony JSON through 003's contributor hook (research R7).</summary>
public sealed class DeskContributor(BeaconRegistry registry, string folder, ColonyStore? store) : IColonyContributor
{
    public string Name => "desk";

    public void Contribute(ColonyContext context, ColonyExtensions extensions)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(extensions);
        extensions.SetTopLevel(Name, DeskView.Section(registry, new DeskContext(folder, context.Colony, store)));
    }
}
