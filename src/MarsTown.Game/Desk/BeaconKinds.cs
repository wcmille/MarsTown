using MarsTown.Desk.Beacons;

namespace MarsTown.Game.Desk;

/// <summary>
/// The beacon kinds the list panel shows, asked by kind name: the actions each kind declares for its selected items.
/// The panel draws the open kind's buttons from it and the controller runs the pressed one through the same kind.
/// </summary>
public sealed class BeaconKinds
{
    private readonly IReadOnlyList<IBeaconKind> kinds;

    public BeaconKinds(BeaconRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        kinds = registry.Kinds;
    }

    /// <summary>The actions <paramref name="kind"/> declares, in button order; none for an unknown kind.</summary>
    public IReadOnlyList<BeaconAction> ActionsOf(string? kind) => kinds.FirstOrDefault(k => k.Name == kind)?.Actions ?? [];

    /// <summary>The action of <paramref name="kind"/> whose button sends <paramref name="verb"/>; null when it declares none.</summary>
    public BeaconAction? Action(string? kind, string verb) => ActionsOf(kind).FirstOrDefault(a => a.Verb == verb);
}
