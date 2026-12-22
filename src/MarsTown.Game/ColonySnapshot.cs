using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>The colony JSON and history events JSON read at one moment, and feature 8's farm when there is one.</summary>
public sealed record ColonySnapshot(string Colony, string Events)
{
    public FarmLayer? Farm { get; init; }

    private (string Json, ColonyView View)? view;
    private (string Json, IReadOnlyList<TickerEvent> Events)? history;

    /// <summary>The colony JSON read, parsed once for the source's farm and the session (performance).</summary>
    public ColonyView View => view is { } v && ReferenceEquals(v.Json, Colony) ? v.View : (view = (Colony, ColonyReader.Read(Colony))).Value.View;

    /// <summary>The history events JSON read, parsed once for the ticker and the sound code (performance).</summary>
    public IReadOnlyList<TickerEvent> History => history is { } h && ReferenceEquals(h.Json, Events) ? h.Events : (history = (Events, Ticker.Read(Events))).Value.Events;

    /// <summary>Snapshots are equal by their JSON and farm; the parsed forms are only kept.</summary>
    public bool Equals(ColonySnapshot? other) =>
        other is not null && Colony == other.Colony && Events == other.Events && Equals(Farm, other.Farm);

    public override int GetHashCode() => HashCode.Combine(Colony, Events, Farm);
}
