namespace MarsTown.Colony.Model;

/// <summary>
/// A place on the map: a registry type and an identity (data-model.md <c>Place</c>). <see cref="Locked"/> is set only
/// for the research facility: true while its latest state is destroyed (research R18); null elsewhere and not written.
/// </summary>
public sealed record Place(string Id, string Type, bool? Locked = null);

/// <summary>An instance of a map-object kind that the UI draws (data-model.md <c>MapObject</c>).</summary>
public sealed record MapObject(string Id, string Kind, string Place, string Label);

/// <summary>A worktree or branch left behind (research R5).</summary>
public sealed record TrashItem(string Kind, string Name, string Reason);

/// <summary>A message Watney wrote into the store.</summary>
public sealed record WatneyMessage(string From, string Text, string RecordedAt);

/// <summary>A status change made outside the game, for the developer's review (research R10).</summary>
public sealed record ReviewFlag(string Feature, string From, string To, string ChangedBy);

/// <summary>Something missing or odd in the sources; never a crash (FR-019).</summary>
public sealed record Warning(string Code, string Subject, string Message);
