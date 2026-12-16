namespace MarsTown.Desk.Beacons;

/// <summary>The registered beacon kinds, in registration order (FR-001, research R6). Later features register theirs.</summary>
public sealed class BeaconRegistry
{
    private readonly List<IBeaconKind> kinds = [];

    public IReadOnlyList<IBeaconKind> Kinds => kinds;

    /// <summary>Adds <paramref name="kind"/> after the kinds already registered.</summary>
    /// <exception cref="ArgumentException">A kind with the same name is already registered.</exception>
    public void Register(IBeaconKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        if (kinds.Exists(k => k.Name == kind.Name))
        {
            throw new ArgumentException($"Beacon kind '{kind.Name}' is already registered.", nameof(kind));
        }

        kinds.Add(kind);
    }
}
